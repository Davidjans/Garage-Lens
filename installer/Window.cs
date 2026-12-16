using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Linq;
using System.Collections.Generic;


internal class Launcher:Form{
    readonly Color ink=Color.FromArgb(246,245,252),mint=Color.FromArgb(80,229,211),sub=Color.FromArgb(177,180,199),pink=Color.FromArgb(255,97,147),panel=Color.FromArgb(30,32,45);
    readonly ComboBox paths=new ComboBox();
    readonly Label caption=new Label(),info=new Label(),model=new Label(),status=new Label(),notice=new Label();
    readonly Button browse=new Button(),scan=new Button(),install=new Button(),remove=new Button(),framework=new Button();
    readonly ProgressBar bar=new ProgressBar();
    Image hero=Image.FromStream(Setup.Resource("car"));
    bool busy,canInstallVise;
    internal Func<string,string> DisplayPath=p=>p;
    string Folder{get{return paths.SelectedItem as string??"";}}
    void Place(Control c,int x,int y,int w,int h,float size,bool bold,Color color){
        c.Bounds=new Rectangle(x,y,w,h);c.Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
        c.ForeColor=color;c.BackColor=BackColor; Controls.Add(c);
        var label=c as Label;if(label!=null){label.TextAlign=ContentAlignment.MiddleLeft;label.AutoEllipsis=true;}
    }
    void Btn(Button b,int x,int y,int w,int h,Color bg,Color fg,Action act){
        Place(b,x,y,w,h,14,true,fg);b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.BackColor=bg;b.Cursor=Cursors.Hand;
        b.Paint+=(sender,e)=>{
            if(b.Enabled)return;
            e.Graphics.Clear(panel);
            TextRenderer.DrawText(e.Graphics,b.Text,b.Font,b.ClientRectangle,Color.FromArgb(141,147,168),
                TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
        };
        b.Click+=(o,e)=>{if(!busy)act();};
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);var g=e.Graphics;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
        g.DrawImage(hero,new Rectangle(317,-6,501,224));
        using(var brush=new LinearGradientBrush(new Rectangle(317,0,129,220),BackColor,Color.Transparent,0f))
            g.FillRectangle(brush,317,0,128,218);
        using(var brush=new LinearGradientBrush(new Rectangle(0,174,820,45),Color.Transparent,BackColor,90f))
            g.FillRectangle(brush,317,174,502,44);
        using(var br=new SolidBrush(BackColor))g.FillRectangle(br,0,218,820,6);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        int i=0;foreach(var c in new[]{mint,Color.FromArgb(199,143,224),pink}){
            int x=35+(i++*19);using(var b=new SolidBrush(c))g.FillPolygon(b,new[]{new Point(x,58),new Point(x+12,34),new Point(x+25,34),new Point(x+13,58)});
        }
        using(var ft=new Font("Segoe UI",42,FontStyle.Bold,GraphicsUnit.Pixel))g.DrawString("Garage Lens",ft,Brushes.White,29,64);
        using(var ft=new Font("Segoe UI",14,FontStyle.Bold,GraphicsUnit.Pixel))using(var b=new SolidBrush(mint))g.DrawString("SCOOTER BROS     /     "+Setup.Version+"   BETA",ft,b,36,125);
        using(var ft=new Font("Segoe UI",14,FontStyle.Regular,GraphicsUnit.Pixel))using(var b=new SolidBrush(sub))g.DrawString("GTA VI  1.0.2.1     •     Windows x64",ft,b,36,152);
        using(var p=new Pen(panel)){g.DrawLine(p,36,221,782,221);g.DrawLine(p,36,448,782,448);}
    }
    internal Launcher(string initial){
        BackColor=Color.FromArgb(14,15,23);Text="Garage Lens   /   Setup";DoubleBuffered=true;
        AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(818,591);StartPosition=FormStartPosition.CenterScreen;
        FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;AllowDrop=true;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Place(caption,35,233,520,30,20,true,ink);
        Place(info,36,266,748,25,14,false,sub);
        Place(paths,36,307,495,38,16,false,ink);
        paths.DropDownStyle=ComboBoxStyle.DropDownList;paths.FlatStyle=FlatStyle.Flat;paths.BackColor=panel;
        paths.DrawMode=DrawMode.OwnerDrawFixed;paths.ItemHeight=29;
        paths.DrawItem+=(sender,args)=>{
            bool highlight=(args.State&DrawItemState.Selected)!=0 && paths.DroppedDown;
            using(var bg=new SolidBrush(highlight?mint:panel))args.Graphics.FillRectangle(bg,args.Bounds);
            var item=args.Index<0?"":paths.Items[args.Index].ToString();
            var rect=Rectangle.Inflate(args.Bounds,-7,0);
            TextRenderer.DrawText(args.Graphics,DisplayPath(item),paths.Font,rect,highlight?BackColor:ink,
                TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.PathEllipsis|TextFormatFlags.NoPrefix);
        };
        paths.DropDownWidth=720;paths.DropDownHeight=200;paths.SelectedIndexChanged+=(s,e)=>RefreshState();
        Btn(browse,543,301,118,38,panel,ink,Choose);
        Btn(scan,669,301,113,38,panel,ink,Scan);
        Place(model,36,351,745,25,16,true,mint);
        Place(status,36,377,745,52,14,false,sub);
        bar.Bounds=new Rectangle(36,432,745,5);bar.Visible=false;Controls.Add(bar);
        Btn(framework,36,466,161,46,panel,mint,Framework);
        Btn(remove,400,466,155,46,panel,ink,()=>Run(true));
        Btn(install,565,466,217,46,mint,BackColor,()=>Run(false));
        Place(notice,36,527,747,49,13,false,sub);
        DragEnter+=(s,e)=>{if(!busy&&e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};
        DragDrop+=(s,e)=>{if(!busy)Pick(((string[])e.Data.GetData(DataFormats.FileDrop))[0]);};
        FormClosing+=(s,e)=>{if(busy)e.Cancel=true;};
        SetLabels();
        if(!String.IsNullOrEmpty(initial))Pick(initial);else Shown+=(s,e)=>Scan();
    }
    void SetLabels(){
        browse.Text="Browse";scan.Text="Refresh";remove.Text="Uninstall";
        caption.Text="Choose your installation";

        info.Text="Select a detected folder or drag your game folder or runner .exe here.";
        notice.Text="413 Studio portraits  •  Automatic matching in Scooter Bros  •  Your settings are preserved.\nReplaced files are backed up in GarageLens-Backups.";
        RefreshState();
    }
    void SetBusy(bool on){busy=on;foreach(var c in new Control[]{paths,install,browse,remove,scan,framework})c.Enabled=!on;bar.Visible=on;bar.Value=0;}
    void RefreshState(){
        var root=Folder;install.Enabled=remove.Enabled=false;
        canInstallVise=false;framework.Text="VISE guide  ↗";framework.BackColor=panel;framework.ForeColor=mint;
        install.Text="Install";
        model.ForeColor=mint;model.Text="Waiting for a folder";
        status.Text="Requires VISE 0.5.x or 0.6.x with Luau and the HUD enabled.";
        if(root=="")return;
        try{
            string exe=Setup.Executable(root);
            bool exists=Setup.Installed(root);
            model.Text=(exe??"—")+"     /     "+(exists?"Garage Lens detected":"New installation");
            string hostVersion;
            var msg=Setup.Check(root,false,out hostVersion);
            model.ForeColor=msg==null?mint:pink;
            status.Text=msg??("VISE"+(hostVersion==""?"":" "+hostVersion)+" and Luau detected. Garage Lens requires game profile 1.0.2.1.");
            install.Text=exists?"Update / repair":"Install Garage Lens";
            if(msg!=null&&msg.StartsWith(Setup.MissingVise,StringComparison.Ordinal)){
                string blocker=Setup.ViseBlock(root);
                if(blocker==null){
                    canInstallVise=true;framework.Text="Install VISE";framework.BackColor=mint;framework.ForeColor=BackColor;
                    status.Text="VISE is missing. Install VISE "+Setup.ViseVersion+" first, then choose Install Garage Lens.";
                }else status.Text=msg+"   "+blocker;
            }
            install.Enabled=msg==null;
            remove.Enabled=exists&&Setup.Check(root,true)==null;
        }catch(Exception e){status.Text=e.Message;}
    }
    void ShowList(List<string> list,string prefer){
        paths.Items.Clear();paths.Items.AddRange(list.ToArray());
        int i=paths.FindStringExact(prefer);paths.SelectedIndex=i>=0?i:list.Count==1?0:-1;
        RefreshState();if(list.Count>1&&paths.SelectedIndex<0)model.Text=list.Count+" folders found. Choose one.";
    }
    async void Scan(){
        string old=Folder;SetBusy(true);model.Text="Scanning…";
        try{var list=await Task.Run(()=>Setup.Discover());if(old!=""&&Directory.Exists(old)&&!list.Contains(old))list.Add(old);SetBusy(false);ShowList(list,old);}
        catch(Exception e){SetBusy(false);RefreshState();status.Text=e.Message;}
    }
    void Pick(string path){
        try{var found=Setup.Find(path,false);if(found.Count==0)found=Setup.Find(path,true);
            ShowList(found,"");if(found.Count==0){model.Text="No supported runner found";model.ForeColor=pink;}}
        catch(Exception e){ShowList(new List<string>(),"");status.Text=e.Message;}
    }
    void Choose(){
        using(var dlg=new OpenFileDialog()){dlg.Filter="Windows (*.exe)|*.exe";dlg.Title="Choose the runner executable";if(dlg.ShowDialog(this)==DialogResult.OK)Pick(dlg.FileName);}
    }
    async void Framework(){
        if(!canInstallVise){
            try{Process.Start(new ProcessStartInfo(Setup.ViseUrl){UseShellExecute=true});}catch{status.Text=Setup.ViseUrl;}
            return;
        }
        var root=Folder;
        string prompt="Download VISE "+Setup.ViseVersion+" from github.com/letilav0/VISE (6.05 MB) and install it here?\n\n"+root+
            "\n\nThis installs the core, xinput1_4.dll, Luau, profiles and licenses with the HUD enabled. VISE can load other plugins in this folder. Only continue if you trust them. Uninstalling Garage Lens leaves VISE in place.";
        if(MessageBox.Show(this,prompt,"Install VISE",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
        SetBusy(true);model.Text="Downloading and verifying VISE "+Setup.ViseVersion+"…";status.Text=root;
        try{
            Action<int> report=n=>BeginInvoke(new Action(()=>bar.Value=n));
            await Task.Run(()=>Setup.InstallVise(root,Setup.Fetch(report),report));
            SetBusy(false);RefreshState();if(install.Enabled)status.Text="VISE installed. Choose Install Garage Lens to finish.";
        }catch(Exception ex){SetBusy(false);RefreshState();status.Text=ex.Message;model.ForeColor=pink;
            MessageBox.Show(this,ex.Message+"\n\nOfficial download\n"+Setup.ViseUrl, "VISE installation stopped", MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    }
    async void Run(bool del){
        var root=Folder;
        if(MessageBox.Show(this,(del?"Remove matching files and keep settings?":(Setup.Installed(root)?"Update or repair":"Install")+" Garage Lens "+Setup.Version+" beta in this folder?")+"\n\n"+root,Text,MessageBoxButtons.OKCancel,MessageBoxIcon.Question)!=DialogResult.OK)return;
        SetBusy(true);model.Text="Checking files…";status.Text=root;
        try{
            var result=await Task.Run(()=>Setup.Apply(root,del,n=>BeginInvoke(new Action(()=>bar.Value=n))));
            SetBusy(false);RefreshState();status.Text=result;
        }catch(Exception e){SetBusy(false);RefreshState();status.Text=e.Message;model.ForeColor=pink;}
    }
    [STAThread] public static int Main(string[] args){
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new Launcher(args.Length==1?args[0]:null));return 0;
    }
}
