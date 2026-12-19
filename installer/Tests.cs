using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Text;
using System.Collections.Generic;
using System.Web.Script.Serialization;

internal static class Tests {
    static int count;
    static void Assert(bool ok,string name){
        if(!ok)throw new Exception(name);
        count++;
    }
    static string Make(string dir,string name,string value="sample"){
        var f=Path.Combine(dir,name);
        Directory.CreateDirectory(Path.GetDirectoryName(f));
        File.WriteAllText(f,value);
        return f;
    }
    static string Manifest(string version){
        return new JavaScriptSerializer().Serialize(new{
            schema="vise.bundle_manifest.v1",version=version,target_build="1.0.2.1",platform="windows-x64",
            abi="1.1",entry_proxy="xinput1_4.dll",core_library="vise_core.dll",bundled_plugins=new[]{"plugins/vise-luau.asi"}
        });
    }
    static void Host(string dir){
        foreach(string f in new[]{"vise_core.dll","xinput1_4.dll","plugins/vise-luau.asi"})Make(dir,f);
        Make(dir,"vise.ini","[vise]\nenable_overlay = true\n");
        Make(dir,"vise-bundle.json",Manifest("0.5.0"));
        Make(dir,"profiles/1.0.2.1.json","{\"build\":\"1.0.2.1\",\"pe_image_size\":184995840,\"coff_timestamp\":\"0x6AF783D4\"}");
        Make(dir,"profiles/natives.1.0.2.1.json",new JavaScriptSerializer().Serialize(new{
            build="1.0.2.1",natives=new[]{
                new{name="UIEVENTS::EVENTS_UI_PEEK_MESSAGE",hash="0x0D8086C86FDC8EFC",rva="0x044CCBA0"},
                new{name="UIEVENTS::_EVENTS_UI_NOTIFY_ARRAY_ADDED_AT",hash="0x8B6E7A69382F1CE0",rva="0x044CC680"},
                new{name="VEHICLE::GET_MAKE_NAME_FROM_VEHICLE_MODEL",hash="0x0ED48AFE8A2DE9E3",rva="0x04A83FD0"},
                new{name="VEHICLE::_GET_VEHICLE_MAKE_TEXT_FROM_MODEL",hash="0x9226881282A84EA0",rva="0x04A86960"},
                new{name="VEHICLE::_GET_VEHICLE_MODEL_FROM_ITEM",hash="0x745232A5EAF4CDBF",rva="0x04A86CA0"}
            }
        }));
    }
    static void Reject(Action action,string label){
        try{action();}catch(InvalidDataException){count++;return;}catch(IOException){count++;return;}
        throw new Exception("Unexpected success: "+label);
    }
    static void TestReleases(){
        var header=File.ReadAllText("source/vise.h");
        Setup.CheckHeader(header.Replace("} vise_host_api_v1;","int appended; } vise_host_api_v1;"));
        Reject(()=>Setup.CheckHeader(header.Replace("VISE_ABI_MAJOR 1","VISE_ABI_MAJOR 2")),"new SDK major");
        Reject(()=>Setup.CheckHeader(header.Replace("*register_tick","*different")),"host ABI changed");
        Reject(()=>Setup.CheckHeader(header.Replace("*draw_canvas","*different")),"HUD ABI changed");
        Assert(Setup.OfferBaseline("","0.10.0")&&Setup.OfferBaseline("0.5.0","0.10.0")&&
            !Setup.OfferBaseline("0.9.0","0.10.0")&&!Setup.OfferBaseline("1.0.0","1.1.0"),"fallback never downgrades");
        var r=new Setup.Release{Number="1.10.2"};
        var asset=new{name=r.Bundle+".zip",browser_download_url=r.Url,state="uploaded",size=12345,digest="sha256:"+new string('a',64)};
        var json=new JavaScriptSerializer().Serialize(new{tag_name="v1.10.2",draft=false,prerelease=false,assets=new[]{asset}});
        Assert(Setup.ParseRelease(Encoding.UTF8.GetBytes(json)).Number==r.Number,"future stable");
        foreach(string bad in new[]{json.Replace("false","true"),json.Replace("github.com","example.org"),
            json.Replace("sha256:","md5:"),json.Replace("12345","-1"),json.Replace("Runner-Bundle","Developer-SDK")})
            Reject(()=>Setup.ParseRelease(Encoding.UTF8.GetBytes(bad)),"unsafe release");
    }
    static void TestUpgrade(string dir,Setup.Release release,byte[] data){
        Make(dir,"vodka.exe");
        var old=Setup.Lookup("0.5.0");
        var previous=Setup.Unpack(old,Setup.Fetch(old,n=>{}));
        foreach(var pair in previous){
            if(pair.Key=="plugins/vise-console.asi")continue;
            var dst=Make(dir,pair.Key);
            File.WriteAllBytes(dst,pair.Value);
        }
        string ini=Make(dir,"vise.ini","[vise]\nenable_overlay=true\n; preserve\n");
        string other=Make(dir,"plugins/custom.asi","untouched");
        string tracker=Make(dir,".vise-install-manifest.json","{\"schema\":\"vise.installer_manifest.v1\",\"installed_files\":[\"custom\"],\"file_hashes\":{\"custom\":\"keep\"}}");
        string proxy=Make(dir,"xinput1_4.dll","different");
        var files=Setup.Unpack(release,data);
        Reject(()=>Setup.ApplyVise(dir,release,files,old.Number,previous,n=>{}),"unknown proxy");
        Assert(File.ReadAllText(proxy)=="different","custom proxy retained");
        File.WriteAllBytes(proxy,previous["xinput1_4.dll"]);
        var snapshot=Directory.GetFiles(dir,"*",SearchOption.AllDirectories).ToDictionary(p=>p,p=>File.ReadAllBytes(p));
        bool interrupted=false;
        Reject(()=>Setup.ApplyVise(dir,release,files,old.Number,previous,n=>{if(n==100){interrupted=true;throw new IOException("interrupt");}}),"rollback");
        Assert(interrupted&&snapshot.All(p=>p.Value.SequenceEqual(File.ReadAllBytes(p.Key))),"restore complete old host");
        Setup.InstallVise(dir,release,data,old.Number,n=>{});
        string actual;
        Assert(Setup.Check(dir,false,out actual)==null&&actual==release.Number,"upgraded host");
        Assert(File.ReadAllText(ini).Contains("preserve")&&File.ReadAllText(other)=="untouched","keep user settings and mods");
        Assert(File.ReadAllText(tracker).Contains(release.Bundle)&&File.ReadAllText(tracker).Contains("keep"),"update official tracking");
        Assert(File.ReadAllBytes(Path.Combine(dir,"plugins/vise-menu.asi")).SequenceEqual(files["plugins/vise-menu.asi"]),"keep existing official menu current");
        Assert(!File.Exists(Path.Combine(dir,"plugins/vise-console.asi")),"do not activate disabled console");
        Reject(()=>Setup.InstallVise(dir,release,data,release.Number,n=>{}),"same version");
        Reject(()=>Setup.InstallVise(dir,release,data,"99.0.0",n=>{}),"downgrade");
        Console.WriteLine("PASS VISE {0} -> {1}, modified proxy, rollback and backup",old.Number,release.Number);
    }
    static void Preview(string dir,bool ready){
        using(var w=new Launcher(dir)){
            w.Opacity=0;w.ShowInTaskbar=false;w.FormBorderStyle=FormBorderStyle.None;
            w.ClientSize=new Size(818,591);w.DisplayPath=path=>ready?@"C:\Games\vodka":@"C:\Games\LarpSandwich\bin";w.Show();w.Refresh();
            using(var bmp=new Bitmap(w.ClientSize.Width,w.ClientSize.Height)){
                w.DrawToBitmap(bmp,w.ClientRectangle);
                bmp.Save(ready?"build/installer.png":"build/vise.png",System.Drawing.Imaging.ImageFormat.Png);
            }
            var buttons=w.Controls.OfType<Button>();
            Assert(buttons.Single(c=>c.Text=="Install Garage Lens").Enabled==ready,"mod button");
            Assert(buttons.Any(c=>c.Text=="Install VISE"&&c.Enabled)==!ready,"VISE button");
            if(ready)Assert(buttons.Any(c=>c.Text=="Check VISE updates"&&c.Enabled),"check for updates");
            w.Close();
        }
    }
    [STAThread] static int Main(){
        try {
            string baseDir=Path.GetFullPath("build/qa-"+Guid.NewGuid().ToString("N").Substring(0,8));
            int i=0;
            foreach(string name in new[]{"vodka.exe","bin/larp.exe","runtime/bin/larp-nerr.exe","target/release/victory.exe",
                "target/diag/revictory.exe","larp/bin/larpslop.exe","gimzzy.exe","bin/larp-zer0.exe","dilih/bin/dilih.exe",
                "jaxe/bin/jaxe.exe","vesper/vesper.exe","foxhound.exe","darner.exe","oceandrive.exe","vodka-rdna.exe","thanos-larp.exe",
                "engine/aura.exe","sousa/bin/SousaTrashBIN.exe","cnf-larp.exe","target/fast/kestrel-next.exe","target/dist/miniVI.exe","bin/LeonidaLarpCity.exe",
                "J-Box.exe","bin/Golden Hour.exe","bin/CNF-Inevitable.exe","VCRR.exe","bin/DelusionFix.exe","bin/SAS larp.exe",
                "SomeRandomGame.exe","JHX.exe","VIKit.exe","Clancy.exe","DarlingLucia.exe","bin/victory-amd.exe",
                "revive-runtime.exe","bin/larp-more-better.exe","larp-battlemage.exe","Larp-Nerr.exe","larp-amd-refined.exe","QuicksilverVI.exe",
                "WIESZJAK.exe","Yotikz.exe","operation-native-larp.exe","Ryuki.exe","Project H4NN4H.exe","Rodrion VI.exe",
                "Vibox.exe","Viking.exe","GhostX.exe","Legend.exe","harp.exe","darp.exe",
                "bandaid.exe"}){
                string parent=Path.Combine(baseDir,"Game été "+(++i));
                var full=Make(parent,name);var folder=Path.GetDirectoryName(full);
                Assert(Setup.Find(parent,false).Single()==folder,name);
                Assert(Setup.Find(full,false).Single()==folder,"drop executable");
                Assert(Setup.Check(folder,false)!=null,"missing VISE");
                Host(folder);
                Assert(Setup.Check(folder,false)==null,"valid layout");
            }
            Assert(Setup.Find(baseDir,true).Count==i,"multiple builds");
            TestReleases();
            string sandwich=Path.Combine(baseDir,"LarpSandwich");
            var launcher=Make(sandwich,"LarpSandwich.exe");
            Make(sandwich,"BUILD.txt","LarpSandwich v0.1.6-beta - Windows x64");
            Assert(Setup.Find(sandwich,false).Count==0,"never install into launcher alone");
            string bin=Path.GetDirectoryName(Make(sandwich,"bin/larp.exe"));
            Assert(Setup.Find(launcher,false).Single()==bin&&Setup.Find(sandwich,true).Single()==bin,"LarpSandwich drop and scan");
            Assert(Setup.BuildLabel(bin).Contains("v0.1.6-beta"),"LarpSandwich build label");
            var renamed=Path.Combine(baseDir,"Fork/bin");
            Make(renamed,"newfork.exe");Make(renamed,"SDL3.dll");
            Assert(Setup.Executable(renamed)==null,"single marker insufficient");
            Make(renamed,"shader_tune_table.json");
            Assert(Setup.Executable(renamed)=="newfork.exe","marked fork");
            Make(renamed,"other.exe");
            Assert(Setup.Executable(renamed)==null,"ambiguous fork");
            string root=Path.Combine(baseDir,"Garage été");
            Make(root,"larp-launcher.exe");Make(root,"vodka-setup.exe");
            Assert(Setup.Find(root,false).Count==0,"ignore installers");
            Make(root,"vodka.exe");Directory.CreateDirectory(Path.Combine(root,"script-host"));
            Assert(Setup.Check(root,false)!=null,"integrated host");
            Host(root);Make(root,"vise.ini","[vise]\n;enable_overlay = true\nenable_overlay = false");
            Assert(Setup.Check(root,false)!=null,"disabled HUD");
            foreach(string ver in new[]{"0.5.0","0.5.2","0.6.0","0.6.2","0.7.0","0.8.0","0.9.0","0.10.0","1.0.0"}){
                Make(root,"vise-bundle.json",Manifest(ver));
                Make(root,"vise.ini","[vise]\ngame_tick = frame\n;enable_overlay = false\n[luau]\nmax_scripts = 32\n");
                string detected;
                Assert(Setup.Check(root,false,out detected)==null&&detected==ver,"default HUD "+ver);
                Make(root,"vise.ini","[vise]\nenable_overlay=true\nenable_overlay = 0 ; off\n[luau]\nenable_overlay = 1");
                Assert(Setup.Check(root,false)!=null,"respect explicit HUD opt-out "+ver);
            }
            foreach(string ver in new[]{"0.4.0","0.6.2-beta","0.6.2.0","invalid"}){
                Make(root,"vise-bundle.json",Manifest(ver));
                Make(root,"vise.ini","[vise]\nenable_overlay = 1");
                Assert(Setup.Check(root,false)!=null,"unverified "+ver);
            }
            Host(root);Make(root,"vise-bundle.json",Manifest("0.9.0").Replace("1.0.2.1","1.0.3.0"));
            Assert(Setup.Check(root,false)!=null,"wrong build");
            Make(root,"vise-bundle.json",Manifest("0.9.0").Replace("1.1","2.0"));
            Assert(Setup.Check(root,false)!=null,"wrong ABI major");
            Host(root);
            string map=Path.Combine(root,"profiles/natives.1.0.2.1.json");
            File.WriteAllText(map,File.ReadAllText(map).Replace("044CCBA0","044CCBA1"));
            Assert(Setup.Check(root,false)!=null,"changed native");
            Host(root);
            Make(root,"vise-bundle.json",Manifest("0.9.0"));
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            string preview=Path.Combine(baseDir,"Preview");
            Make(preview,"vodka.exe");Host(preview);
            Preview(preview,true);
            var clean=Path.Combine(baseDir,"Clean");
            Make(clean,"larp.exe");
            Assert(Setup.ViseBlock(clean)==null,"VISE offered");
            Preview(sandwich,false);
            var release=Setup.Lookup();
            Setup.VerifySdk(release,true);
            byte[] data=Setup.Fetch(release,n=>{});
            data[0]^=1;
            try{Setup.InstallVise(clean,release,data,"",n=>{});throw new Exception("digest not checked");}catch(InvalidDataException){}
            Assert(Setup.ViseBlock(clean)==null,"reject changed download");
            data[0]^=1;
            try{Setup.InstallVise(clean,release,data,"",n=>{if(n>=90)throw new IOException("test");});throw new Exception("rollback not tested");}catch(IOException){}
            Assert(Setup.ViseBlock(clean)==null,"VISE rollback");
            Setup.InstallVise(clean,release,data,"",n=>{});
            Assert(Setup.Check(clean,false)==null&&Setup.ViseBlock(clean)!=null,"VISE ready");
            string stock=File.ReadAllText(Path.Combine(clean,"vise.ini")),actual;
            Assert(Setup.Check(clean,false,out actual)==null&&actual==release.Number,"official VISE bundle");
            TestUpgrade(Path.Combine(baseDir,"Upgrade"),release,data);
            Assert(Setup.CanUpgrade(clean,actual),"available for future upgrades");
            Setup.Apply(clean,false,n=>{});
            Assert(File.ReadAllText(Path.Combine(clean,"vise.ini"))==stock,"keep stock INI");
            string carDir=Path.Combine(clean,"plugins/GarageLens");
            Assert(File.ReadAllText(Path.Combine(clean,"scripts/GarageLens.luau")).Contains("GLNative:begin"),"native script");
            Assert(File.ReadAllText(Path.Combine(carDir,"GarageLens.ini")).Contains("Standouts=1"),"auto matching on");
            Assert(Directory.GetFiles(Path.Combine(carDir,"portraits"),"*.png").Length==194,"original set");
            Assert(Directory.GetFiles(Path.Combine(carDir,"standouts"),"*.png").Length==15,"atlas set");
            Assert(File.ReadAllText(Path.Combine(carDir,"Standouts.html")).Contains("standouts/atlas14.png"),"offline gallery");
            Assert(!File.Exists(Path.Combine(carDir,"aliases.txt")),"no OCR files in fresh installs");
            Assert(File.ReadAllBytes(Path.Combine(clean,"plugins/GarageLens.asi")).SequenceEqual(File.ReadAllBytes("plugins/GarageLens.asi")),"native binary");
            Console.WriteLine("Fresh installation at {0}",clean);
            var collision=Path.Combine(baseDir,"Other");
            Make(collision,"vodka.exe");var proxy=Make(collision,"xinput1_4.dll","other");
            try{Setup.InstallVise(collision,release,data,"",n=>{});throw new Exception("conflict");}catch(IOException){}
            Assert(File.ReadAllText(proxy)=="other","existing proxy protected");
            string unrelated=Make(root,"plugins/other.asi"),ini=Make(root,"plugins/GarageLens/GarageLens.ini","my settings"),
                aliases=Make(root,"plugins/GarageLens/aliases.txt","my aliases"),script=Path.Combine(root,"scripts/GarageLens.luau"),
                asi=Path.Combine(root,"plugins/GarageLens.asi"),tiles=Path.Combine(root,"plugins/GarageLens/portraits");
            int progress=0;
            Setup.Apply(root,false,n=>progress=n);
            Assert(progress==100&&File.Exists(asi)&&File.Exists(script)&&Directory.GetFiles(tiles,"*.png").Length==194,"installed");
            Setup.Apply(root,false,n=>{});
            var backups=Path.Combine(root,"GarageLens-Backups");
            Assert(!Directory.Exists(backups),"no redundant backup");
            File.WriteAllText(asi,"previous plugin");File.WriteAllText(script,"previous script");
            string sheet=Path.Combine(root,"plugins/GarageLens/standouts/atlas14.png");
            File.Delete(sheet);
            Setup.Apply(root,false,n=>{});
            Assert(File.Exists(sheet)&&File.ReadAllText(script).Contains("GLNative:begin"),"upgrade native script and repair atlas");
            Assert(Directory.GetFiles(backups,"GarageLens.asi",SearchOption.AllDirectories).Any(p=>File.ReadAllText(p)=="previous plugin"),"ASI backup");
            Assert(Directory.GetFiles(backups,"GarageLens.luau",SearchOption.AllDirectories).Any(p=>File.ReadAllText(p)=="previous script"),"script backup");
            Assert(File.ReadAllText(ini)=="my settings"&&File.ReadAllText(aliases)=="my aliases","settings preserved on upgrade");
            var tile=Directory.GetFiles(tiles,"*.png")[0];File.WriteAllText(tile,"previous");
            File.WriteAllText(sheet,"old sheet");File.WriteAllText(script,"old companion");
            bool failed=false;
            using(var held=new FileStream(asi,FileMode.Open,FileAccess.Read,FileShare.None)){
                try{Setup.Apply(root,false,n=>{});}catch(IOException){failed=true;}
            }
            Assert(failed&&File.ReadAllText(tile)=="previous"&&Directory.Exists(backups),"rollback");
            Assert(File.ReadAllText(sheet)=="old sheet"&&File.ReadAllText(script)=="old companion","consistent rollback");
            Setup.Apply(root,false,n=>{});
            Assert(new FileInfo(tile).Length>10000,"repaired");
            Assert(Directory.GetFiles(backups,Path.GetFileName(tile),SearchOption.AllDirectories).Any(f=>File.ReadAllText(f)=="previous"),"backup");
            File.WriteAllText(tile,"custom");
            Setup.Apply(root,true,n=>{});
            Assert(!File.Exists(asi)&&!File.Exists(script)&&Directory.GetFiles(tiles).Length==1,"uninstalled");
            Assert(!File.Exists(sheet)&&!File.Exists(Path.Combine(root,"plugins/GarageLens/Standouts.html")),"gallery removed");
            Assert(File.ReadAllText(tile)=="custom"&&File.ReadAllText(ini)=="my settings"&&File.ReadAllText(aliases)=="my aliases"&&File.ReadAllText(unrelated)=="sample","preserved");
            Console.WriteLine("PASS {0} checks, {1} layouts",count,i);return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}
