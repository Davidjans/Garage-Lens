// Standalone downloader for the user-selected local cache. No elevated rights needed.
using System;
using System.IO;
using System.Net;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Media.Imaging;
using System.Security.Cryptography;
using System.Threading;
class ImageSetup {
    static string Hash(byte[] bytes) {
        using (var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
    }
    [STAThread] static int Main(string[] args) {
        int failed=0, done=0;
        try {
            string root=AppDomain.CurrentDomain.BaseDirectory;
            string folder=Path.Combine(root,"plugins","GarageLens","images");
            string manifest=Path.Combine(root,"images.tsv");
            Directory.CreateDirectory(folder);
            Console.WriteLine("Garage Lens    |    GTA VI Explorer / Mic Scripts");
            Console.WriteLine("Downloading the local catalog from six.mics.dev and api.leonidahub.org. No game data is sent.");
            ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
            using(var web=new WebClient()) {
                web.Headers["User-Agent"]="GarageLens/0.4.1";
                foreach(var row in File.ReadAllLines(manifest)) {
                    if(String.IsNullOrWhiteSpace(row)) continue;
                    string[] fields=row.Split('\t');
                    string id=fields[0], url=fields[1], sha=fields[2];
                    bool special=id=="elegyventuras" && url=="https://api.leonidahub.org/media/gallery/annis-venturas-blvd-elegy-del-90-d866bae9eccd-3840x2160.jpg" && sha=="561FB15066C0C51BF799C3B1FB295CFBEEE7B5287F1BCF826E7D99EA81AEBCC5";
                    if(!Regex.IsMatch(id,@"^[a-z0-9_]+$")||
                       !special && !Regex.IsMatch(url,@"^https://six\.mics\.dev/explorer/assets/thumbs_hq/[a-zA-Z0-9_-]+\.webp$")||
                       !Regex.IsMatch(sha,@"^[A-F0-9]{64}$")) throw new Exception("Invalid catalog entry");
                    string output=Path.Combine(folder,id+".png");
                    if(File.Exists(output) && new FileInfo(output).Length>256) {done++;continue;}
                    try {
                        byte[] bytes=null;
                        if(args.Length==2 && args[0]=="--from-cache")bytes=File.ReadAllBytes(Path.Combine(args[1],id+(special?".jpg":".webp")));
                        else {
                            for(int i=0;i<3;i++) {
                                try {Thread.Sleep(180);bytes=web.DownloadData(url);break;}
                                catch(WebException e) {
                                    var r=e.Response as HttpWebResponse;
                                    if(i==2||r!=null&&(int)r.StatusCode<500)throw;
                                    Thread.Sleep(1800);
                                }
                            }
                        }
                        if(Hash(bytes)!=sha) throw new Exception("The source image changed. Check for an updated list.");
                        using(var m=new MemoryStream(bytes)) {
                            BitmapSource f;
                            if(special){
                                var img=new BitmapImage();img.BeginInit();img.StreamSource=m;
                                img.CacheOption=BitmapCacheOption.OnLoad;img.DecodePixelWidth=960;img.EndInit();f=img;
                            }else f=BitmapFrame.Create(m,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
                            if(f.PixelWidth<80||f.PixelWidth>2048||f.PixelHeight<80||f.PixelHeight>2048)throw new Exception("Unexpected dimensions");
                            var enc=new PngBitmapEncoder();
                            enc.Frames.Add(BitmapFrame.Create((BitmapSource)f,null,null,null));
                            using(var stream=File.Create(output+".part"))enc.Save(stream);
                            if(File.Exists(output))File.Replace(output+".part",output,null);else File.Move(output+".part",output);
                        }
                        done++;
                        Console.Write("\r{0}   {1,-24} ",done,id);
                    } catch(Exception e) {
                        failed++;Console.WriteLine("\n{0} - {1}",id,e.Message);
                        if(failed>=5&&done==0)throw new Exception("Check Internet access and the Windows WebP Image Extensions.");
                    }
                }
            }
            Console.WriteLine("\n{0} ready, {1} failed. See README.txt for installation instructions.",done,failed);
        } catch(Exception e){Console.WriteLine("\n"+e.Message);failed++;}
        if(args.Length==0 && !Console.IsInputRedirected){Console.WriteLine("Press Enter to exit.");Console.ReadLine();}
        return failed==0?0:1;
    }
}
