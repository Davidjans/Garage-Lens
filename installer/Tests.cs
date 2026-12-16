using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Reflection;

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
    static void Host(string dir){
        foreach(string f in new[]{"vise_core.dll","xinput1_4.dll","plugins/vise-luau.asi","profiles/1.0.2.1.json","profiles/natives.1.0.2.1.json"})
            Make(dir,f);
        Make(dir,"vise.ini","[vise]\nenable_overlay = true\n");
        Make(dir,"vise-bundle.json","{\"version\":\"0.5.0\",\"target_build\":\"1.0.2.1\"}");
    }
    static void Preview(string dir,bool ready){
        using(var w=new Launcher(dir)){
            w.Opacity=0;w.ShowInTaskbar=false;w.FormBorderStyle=FormBorderStyle.None;
            w.ClientSize=new Size(818,591);w.DisplayPath=path=>ready?@"C:\Games\vodka":@"C:\Games\LARP\bin";w.Show();w.Refresh();
            using(var bmp=new Bitmap(w.ClientSize.Width,w.ClientSize.Height)){
                w.DrawToBitmap(bmp,w.ClientRectangle);
                bmp.Save(ready?"build/installer.png":"build/vise.png",System.Drawing.Imaging.ImageFormat.Png);
            }
            var buttons=w.Controls.OfType<Button>();
            Assert(buttons.Single(c=>c.Text=="Install Garage Lens").Enabled==ready,"mod button");
            Assert(buttons.Any(c=>c.Text=="Install VISE"&&c.Enabled)==!ready,"VISE button");
            w.Close();
        }
    }
    [STAThread] static int Main(){
        try {
            string baseDir=Path.GetFullPath("build/qa-"+Guid.NewGuid().ToString("N").Substring(0,8));
            int i=0;
            foreach(string name in new[]{"vodka.exe","bin/larp.exe","runtime/bin/larp-nerr.exe","target/release/victory.exe",
                "target/diag/revictory.exe","larp/bin/larpslop.exe","gimzzy.exe","bin/larp-zer0.exe","dilih/bin/dilih.exe",
                "jaxe/bin/jaxe.exe","vesper/vesper.exe","foxhound.exe","darner.exe","oceandrive.exe","vodka-rdna.exe","thanos-larp.exe"}){
                string parent=Path.Combine(baseDir,"Game été "+(++i));
                var full=Make(parent,name);var folder=Path.GetDirectoryName(full);
                Assert(Setup.Find(parent,false).Single()==folder,name);
                Assert(Setup.Find(full,false).Single()==folder,"drop executable");
                Assert(Setup.Check(folder,false)!=null,"missing VISE");
                Host(folder);
                Assert(Setup.Check(folder,false)==null,"valid layout");
            }
            Assert(Setup.Find(baseDir,true).Count==i,"multiple builds");
            string root=Path.Combine(baseDir,"Garage été");
            Make(root,"larp-launcher.exe");Make(root,"vodka-setup.exe");
            Assert(Setup.Find(root,false).Count==0,"ignore installers");
            Make(root,"vodka.exe");Directory.CreateDirectory(Path.Combine(root,"script-host"));
            Assert(Setup.Check(root,false)!=null,"integrated host");
            Host(root);Make(root,"vise.ini","[vise]\n;enable_overlay = true\nenable_overlay = false");
            Assert(Setup.Check(root,false)!=null,"disabled HUD");
            foreach(string ver in new[]{"0.5.0","0.5.2","0.6.0","0.6.2"}){
                Make(root,"vise-bundle.json","{\"version\":\""+ver+"\",\"target_build\":\"1.0.2.1\"}");
                Make(root,"vise.ini","[vise]\ngame_tick = frame\n;enable_overlay = false\n[luau]\nmax_scripts = 32\n");
                string detected;
                Assert(Setup.Check(root,false,out detected)==null&&detected==ver,"default HUD "+ver);
                Make(root,"vise.ini","[vise]\nenable_overlay=true\nenable_overlay = 0 ; off\n[luau]\nenable_overlay = 1");
                Assert(Setup.Check(root,false)!=null,"respect explicit HUD opt-out "+ver);
            }
            foreach(string ver in new[]{"0.4.0","0.7.0","0.6.2-beta","0.6.2.0","1.0.0"}){
                Make(root,"vise-bundle.json","{\"version\":\""+ver+"\",\"target_build\":\"1.0.2.1\"}");
                Make(root,"vise.ini","[vise]\nenable_overlay = 1");
                Assert(Setup.Check(root,false)!=null,"unverified "+ver);
            }
            Host(root);Make(root,"vise-bundle.json","{\"target_build\":\"1.0.3.0\",\"version\":\"0.5.0\"}");
            Assert(Setup.Check(root,false)!=null,"wrong build");
            Host(root);
            Make(root,"vise-bundle.json","{\"version\":\"0.6.2\",\"target_build\":\"1.0.2.1\"}");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Preview(root,true);
            var clean=Path.Combine(baseDir,"Clean");
            Make(clean,"larp.exe");
            Assert(Setup.ViseBlock(clean)==null,"VISE offered");
            Preview(clean,false);
            byte[] data=Setup.Fetch(n=>{});
            data[0]^=1;
            try{Setup.InstallVise(clean,data,n=>{});throw new Exception("digest not checked");}catch(InvalidDataException){}
            Assert(Setup.ViseBlock(clean)==null,"reject changed download");
            data[0]^=1;
            try{Setup.InstallVise(clean,data,n=>{if(n>=90)throw new IOException("test");});throw new Exception("rollback not tested");}catch(IOException){}
            Assert(Setup.ViseBlock(clean)==null,"VISE rollback");
            Setup.InstallVise(clean,data,n=>{});
            Assert(Setup.Check(clean,false)==null&&Setup.ViseBlock(clean)!=null,"VISE ready");
            string stock=File.ReadAllText(Path.Combine(clean,"vise.ini")),actual;
            Assert(Setup.Check(clean,false,out actual)==null&&actual=="0.6.2","official VISE bundle");
            Assert(!stock.Contains("enable_overlay")&&stock.Contains("game_tick = frame"),"stock 0.6.2 configuration");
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
            try{Setup.InstallVise(collision,data,n=>{});throw new Exception("conflict");}catch(IOException){}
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
