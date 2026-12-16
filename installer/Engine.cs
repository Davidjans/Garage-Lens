using System;
using System.IO;
using System.IO.Compression;

using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;

using System.Text.RegularExpressions;
using System.Security.Cryptography;

[assembly: AssemblyTitle("Garage Lens Setup")]
[assembly: AssemblyProduct("Garage Lens")]
[assembly: AssemblyVersion("0.5.1.0")]
[assembly: AssemblyFileVersion("0.5.1.0")]
[assembly: AssemblyInformationalVersion("0.5.1 beta")]

internal static partial class Setup {
    internal const string Version="0.5.1";
    internal const string ViseVersion="0.6.2";
    internal const string ViseUrl="https://github.com/letilav0/VISE/releases/tag/v"+ViseVersion;
    internal const string MissingVise="VISE is incomplete or missing • ";
    internal static readonly string[] Layouts={"","bin","runtime","runtime/bin","target/release","target/diag","target/debug","larp/bin","vodka/bin","minixs/bin","dilih/bin","jaxe/bin","vesper","larp","vodka"};
    static readonly Regex Runner=new Regex(@"^(?:larp[\w.-]*|vodka[\w.-]*|gimzzy[\w.-]*|gimmzy[\w.-]*|scarlett[\w.-]*|thanos[\w.-]*|kittygasm[\w.-]*|dilih[\w.-]*|jaxe[\w.-]*|minixs[\w.-]*|darner[\w.-]*|(?:re)?victory[\w.-]*|oceandrive[\w.-]*|vesper[a]?|foxhound|bandaid|nerr|harp|darp|kestrel|vibox|ghostx|larpcity|quicksilvervi|viking|legend|vice|xmem(?:-win)?|ditto)\.exe$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    const string Asi="plugins/GarageLens.asi",Dir="plugins/GarageLens/",Script="scripts/GarageLens.luau";
    static bool Setting(string n){return n==Dir+"GarageLens.ini";}
    internal static string Executable(string root){
        if(!Directory.Exists(root))return null;
        return Directory.EnumerateFiles(root,"*.exe").Select(Path.GetFileName)
            .Where(n=>Runner.IsMatch(n)&&!Regex.IsMatch(n,"launcher|setup|installer|stock|unins|updat|crash",RegexOptions.IgnoreCase))
            .OrderBy(n=>n.Length).FirstOrDefault();
    }
    internal static List<string> Find(string path,bool children){
        var result=new List<string>();
        if(String.IsNullOrWhiteSpace(path))return result;
        path=Path.GetFullPath(path.Trim().Trim('"'));
        if(File.Exists(path))path=Path.GetDirectoryName(path);
        if(!Directory.Exists(path))return result;
        var dirs=new List<string>{path};
        if(children)try{dirs.AddRange(Directory.EnumerateDirectories(path).Take(100));}catch(IOException){}catch(UnauthorizedAccessException){}
        foreach(var d in dirs)foreach(var sub in Layouts){
            var p=Path.GetFullPath(Path.Combine(d,sub)).TrimEnd('\\');
            try {
                if(p.Length>2&&Directory.Exists(p)&&!result.Contains(p,StringComparer.OrdinalIgnoreCase)&&Executable(p)!=null)result.Add(p);
            }catch(IOException){}catch(UnauthorizedAccessException){}
        }
        return result;
    }
    internal static List<string> Discover(){
        string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var found=new List<string>();
        foreach(var d in new[]{AppDomain.CurrentDomain.BaseDirectory,Environment.CurrentDirectory,
            Path.Combine(local,"AmericasLauncher","sources"),Path.Combine(local,"Ignition","runners")})
            found.AddRange(Find(d,d.StartsWith(local+"\\",StringComparison.OrdinalIgnoreCase)));
        foreach(var drive in DriveInfo.GetDrives().Where(d=>d.DriveType==DriveType.Fixed&&d.IsReady))
            found.AddRange(Find(Path.Combine(drive.RootDirectory.FullName,"Games"),true));
        return found.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(p=>p).ToList();
    }
    internal static bool Installed(string root){return File.Exists(Path.Combine(root,Asi));}
    internal static string Check(string root,bool uninstall){
        string ignored;
        return Check(root,uninstall,out ignored);
    }
    internal static string Check(string root,bool uninstall,out string hostVersion){
        hostVersion="";
        string exe=Executable(root);
        if(exe==null)return "Choose the runner folder or its .exe file.";
        foreach(var file in Directory.GetFiles(root,"*.exe").Where(f=>Runner.IsMatch(Path.GetFileName(f))))
           foreach(var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(file)))
             using(p){try{if(!String.Equals(p.MainModule.FileName,file,StringComparison.OrdinalIgnoreCase))continue;}catch{}
                return "Close the game and runner, then refresh.";}
        if(uninstall)return null;
        foreach(string f in new[]{"vise_core.dll","xinput1_4.dll","vise.ini","plugins/vise-luau.asi","profiles/1.0.2.1.json","profiles/natives.1.0.2.1.json"})
            if(!File.Exists(Path.Combine(root,f))){
                if(Directory.Exists(Path.Combine(root,"script-host")))return "Integrated host detected. Do not install a second VISE.";
                return MissingVise+f;
            }
        string bundle=Path.Combine(root,"vise-bundle.json");
        if(File.Exists(bundle)){
            string json=File.ReadAllText(bundle);
            if(!Regex.IsMatch(json,"\"target_build\"\\s*:\\s*\"1\\.0\\.2\\.1\""))
                return "Unsupported VISE game profile. Garage Lens requires 1.0.2.1.";
            var version=Regex.Match(json,"\"version\"\\s*:\\s*\"(0\\.[56]\\.[0-9]+)\"");
            if(!version.Success)return "Unverified VISE version. Use VISE "+ViseVersion+" for game profile 1.0.2.1.";
            hostVersion=version.Groups[1].Value;
        }
        // CoreConfig defaults to the vise section and enables the HUD in both
        // release lines. The official 0.6.2 INI omits enable_overlay entirely.
        bool inVise=true,overlay=true;
        foreach(string line in File.ReadLines(Path.Combine(root,"vise.ini"))){
            string value=line.Split(';','#')[0].Trim();
            if(value.StartsWith("["))inVise=Regex.IsMatch(value,@"(?i)^\[\s*vise\s*\]$");
            if(inVise&&Regex.IsMatch(value,@"(?i)^enable_overlay\s*="))
                overlay=Regex.IsMatch(value,@"(?i)^enable_overlay\s*=\s*(true|1)$");
        }
        if(!overlay)
            return "Set enable_overlay = true in vise.ini, then refresh.";
        return null;
    }
    internal static Stream Resource(string name){return Assembly.GetExecutingAssembly().GetManifestResourceStream(name);}
    static string Hash(Stream stream){using(stream)using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");}
    static string HashFile(string file){return Hash(File.OpenRead(file));}
    static string Safe(string root,string key){
        if(key.Contains("..")||key.Contains(":")||key.Contains("\\")||key.StartsWith("/")||key.Contains("//"))throw new InvalidDataException(key);
        string path=root;
        foreach(var part in key.Split('/')){
            path=Path.Combine(path,part);
            if((File.Exists(path)||Directory.Exists(path))&&(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
                throw new IOException("Linked path blocked • "+path);
        }
        if(!Path.GetFullPath(path).StartsWith(root+"\\",StringComparison.OrdinalIgnoreCase))throw new IOException(key);
        return path;
    }
    internal static string Apply(string path,bool remove,Action<int> progress){
        var root=Path.GetFullPath(path).TrimEnd('\\');
        string err=Check(root,remove);if(err!=null)throw new IOException(err);
        using(var zip=new ZipArchive(Resource("GarageLens.zip"),ZipArchiveMode.Read)){
            var entries=zip.Entries.Where(e=>e.Name!="").OrderBy(e=>e.FullName==Asi?1:0).ToArray();
            var names=new HashSet<string>(entries.Select(e=>e.FullName),StringComparer.OrdinalIgnoreCase);
            if(entries.Length!=215||names.Count!=entries.Length||!names.Contains(Asi)||!names.Contains(Script)||
               !names.Contains(Dir+"GarageLens.ini")||!names.Contains(Dir+"NOTICE.txt")||!names.Contains(Dir+"studio.png")||!names.Contains(Dir+"Standouts.html")||
               names.Count(n=>n.StartsWith(Dir+"portraits/",StringComparison.Ordinal)&&n.EndsWith(".png",StringComparison.Ordinal))!=194||
               !Enumerable.Range(0,15).All(i=>names.Contains(Dir+"standouts/atlas"+i.ToString("00")+".png")))
                throw new InvalidDataException("Payload");
            string stamp=DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,8);
            string backup=Safe(root,"GarageLens-Backups/"+stamp);
            var undo=new Stack<Action>();int changed=0,kept=0,backed=0,number=0;
            try{
                foreach(var entry in entries){
                    string key=entry.FullName;
                    if(key!=Asi&&key!=Script&&!key.StartsWith(Dir,StringComparison.Ordinal))throw new InvalidDataException(key);
                    string dst=Safe(root,key),old=Path.Combine(backup,key);
                    bool exists=File.Exists(dst);
                    progress(++number*100/entries.Length);
                    if(Setting(key)&&(exists||remove)){kept++;continue;}
                    string expected=Hash(entry.Open());
                    bool same=exists&&expected==HashFile(dst);
                    if(remove?!same:same){if(remove&&exists)kept++;continue;}
                    if(exists){
                        Directory.CreateDirectory(Path.GetDirectoryName(old));
                        File.Copy(dst,old,false);
                        if(HashFile(dst)!=HashFile(old))throw new IOException(key);
                        backed++;
                    }
                    if(remove){
                        File.Delete(dst);
                    }else{
                        Directory.CreateDirectory(Path.GetDirectoryName(dst));
                        string temp=dst+"."+stamp+".part";
                        try{
                            using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write))
                            using(var input=entry.Open())input.CopyTo(output);
                            if(HashFile(temp)!=expected)throw new InvalidDataException(key);
                            if(exists)File.Replace(temp,dst,null);else File.Move(temp,dst);
                        }finally{if(File.Exists(temp))File.Delete(temp);}
                    }
                    undo.Push(()=>{if(exists)File.Copy(old,dst,true);else if(File.Exists(dst)&&HashFile(dst)==expected)File.Delete(dst);});
                    changed++;
                }
            }catch(Exception ex){
                bool restored=true;
                while(undo.Count>0)try{undo.Pop()();}catch{restored=false;}
                throw new IOException(ex.Message+"  "+(restored?"Changes reverted.":"Manual recovery • "+backup),ex);
            }
            return (remove?"Files removed":"Installation verified")+" • "+changed+
                (backed>0?"   Backup • "+"GarageLens-Backups\\"+stamp:"")+
                (remove&&kept>1?"   Modified files kept.":"");
        }
    }
}
