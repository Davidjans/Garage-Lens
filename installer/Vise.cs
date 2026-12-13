using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Text;

internal static partial class Setup {
    const string Bundle="VISE-Runner-Bundle-0.5.0-windows-x64";
    const string DownloadUrl="https://github.com/letilav0/VISE/releases/download/v0.5.0/"+Bundle+".zip";
    const string Digest="48B2D7D421A384FF0B4AAD9E3B41F70176417D8DEC862C07F164D64DB8441A6E";
    const int Size=5466027;
    const string Defaults="[vise]\r\ntick_hz = 60\r\nlog_level = info\r\nenable_luau_watch = true\r\nenable_overlay = true\r\n\r\n[luau]\r\nmax_scripts = 32\r\n";
    // Keep the entry proxy last so a partial install cannot activate the host.
    static readonly string[] Parts={
        "licenses/VISE.txt","licenses/Luau.txt","profiles/1.0.2.1.json","profiles/natives.1.0.2.1.json",
        "vise.ini","vise-bundle.json","plugins/vise-luau.asi","vise_core.dll","xinput1_4.dll"
    };
    internal static string ViseBlock(string root){
        var problem=Check(root,true);
        if(problem!=null)return problem;
        if(Directory.Exists(Path.Combine(root,"script-host")))return "Integrated host detected. Do not install a second VISE.";
        foreach(var key in new[]{"ViceHook.dll","dinput8.dll","xinput1_4.dll.off",".vise-install-manifest.json",".vise-manage-manifest.json","version.dll","dsound.dll","dxgi.dll"})
            if(File.Exists(Path.Combine(root,key)))return "Existing loader or installation detected • "+key+". Check the VISE guide.";
        foreach(var key in Parts){
            string path=Safe(root,key);
            if(File.Exists(path)||Directory.Exists(path))return "Existing file • "+key+". Use the VISE installer to check or repair it.";
        }
        return null;
    }
    internal static byte[] Fetch(Action<int> progress){
        ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
        var req=(HttpWebRequest)WebRequest.Create(DownloadUrl);
        req.UserAgent="Garage-Lens-Setup/"+Version;req.Timeout=30000;req.ReadWriteTimeout=30000;
        using(var response=(HttpWebResponse)req.GetResponse())
        using(var input=response.GetResponseStream()){
            if(response.ResponseUri.Scheme!="https"||response.StatusCode!=HttpStatusCode.OK)throw new IOException("Unable to retrieve VISE over HTTPS.");
            var data=new byte[Size];int pos=0,last=-1;
            while(pos<Size){
                int n=input.Read(data,pos,Size-pos);
                if(n==0)break;
                pos+=n;
                int done=pos*75/Size;if(done!=last){progress(done);last=done;}
            }
            if(pos!=Size||input.ReadByte()!=-1)throw new InvalidDataException("Unexpected VISE download size. Check your connection.");
            return data;
        }
    }
    internal static void InstallVise(string path,byte[] data,Action<int> progress){
        string root=Path.GetFullPath(path).TrimEnd('\\');
        if(root.Length<=2)throw new IOException(path);
        if(data.Length!=Size||Hash(new MemoryStream(data))!=Digest)throw new InvalidDataException("VISE SHA-256 mismatch. Installation stopped.");
        var blocker=ViseBlock(root);if(blocker!=null)throw new IOException(blocker);
        var written=new Stack<KeyValuePair<string,string>>();
        try{
            using(var zip=new ZipArchive(new MemoryStream(data),ZipArchiveMode.Read)){
                foreach(var key in Parts){
                    var entry=zip.GetEntry(Bundle+"/"+key);
                    if(entry==null)throw new InvalidDataException(key);
                    string dst=Safe(root,key);
                    Directory.CreateDirectory(Path.GetDirectoryName(dst));
                    string temp=dst+"."+Guid.NewGuid().ToString("N")+".part";
                    try{
                        byte[] bytes;
                        using(var buffer=new MemoryStream()){
                            using(var input=entry.Open())input.CopyTo(buffer);
                            bytes=key=="vise.ini"?Encoding.ASCII.GetBytes(Defaults):buffer.ToArray();
                        }
                        string expected=Hash(new MemoryStream(bytes));
                        using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write))file.Write(bytes,0,bytes.Length);
                        if(HashFile(temp)!=expected)throw new IOException(key);
                        File.Move(temp,dst);
                        written.Push(new KeyValuePair<string,string>(dst,expected));
                        progress(75+written.Count*25/Parts.Length);
                    }finally{if(File.Exists(temp))File.Delete(temp);}
                }
            }
            var failure=Check(root,false);if(failure!=null)throw new IOException(failure);
        }catch(Exception ex){
            bool restored=true;
            foreach(var pair in written)try{
                if(HashFile(pair.Key)==pair.Value)File.Delete(pair.Key);else restored=false;
            }catch{restored=false;}
            throw new IOException(ex.Message+(restored?" Changes reverted.":" Check remaining VISE files."),ex);
        }
    }
}
