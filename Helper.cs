using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Forms;
using R = System.Drawing.Rectangle;
using A = System.Windows.Automation.AutomationElement;
using CT = System.Windows.Automation.ControlType;

// Standalone, offline display aid. Does not issue input or modify the target.
sealed class Labels : Form {
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out R4 r);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint id);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr c);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [StructLayout(LayoutKind.Sequential)] struct R4 {public int x,y,r,b;}
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h,uint cmd);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int attr,out int value,int size);
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
    static readonly string appPath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Programs\GitHub Copilot\github.exe");
    readonly Translator translator=new Translator();
    static bool CanShow(IntPtr h){
        int hidden;
        return h!=IntPtr.Zero && IsWindowVisible(h) && !IsIconic(h) &&
            (DwmGetWindowAttribute(h,14,out hidden,4)!=0 || hidden==0);
    }
    class Mark {public string zh; public R box; public int role; public bool side; public bool heading;}
    class Frame {public List<Mark> marks=new List<Mark>();public IntPtr target;public R area;public float scale;public int time;}
    volatile Frame frame;
    Frame shown;
    volatile bool paused,stop;
    bool light=false;
    NotifyIcon tray;
    Icon badge;
    System.Windows.Forms.Timer clock=new System.Windows.Forms.Timer();
    protected override bool ShowWithoutActivation {get{return true;}}
    protected override CreateParams CreateParams {get{var cp=base.CreateParams;
        cp.ExStyle |= 0x08000000 | 0x00080000 | 0x00000020 | 0x80;return cp;}}
    protected override void WndProc(ref Message m){
        if(m.Msg==0x84){m.Result=(IntPtr)(-1);return;}base.WndProc(ref m);
    }
    static R BoundsOf(IntPtr h) {
        R4 p;if(!GetWindowRect(h,out p))return R.Empty;
        return R.FromLTRB(p.x,p.y,p.r,p.b);
    }
    static bool Target(IntPtr h) {
        uint id; GetWindowThreadProcessId(h,out id);
        using(var p=System.Diagnostics.Process.GetProcessById((int)id)){
            return p.ProcessName.Equals("github",StringComparison.OrdinalIgnoreCase) &&
                string.Equals(p.MainModule.FileName,appPath,StringComparison.OrdinalIgnoreCase);
        }
    }
    static Icon MakeIcon(){
        using(Bitmap b=new Bitmap(32,32))using(Graphics g=Graphics.FromImage(b)){
            g.Clear(Color.FromArgb(6,122,100));
            using(Font f=new Font("Microsoft YaHei UI",23,FontStyle.Bold,GraphicsUnit.Pixel))
            g.DrawString("中",f,Brushes.White,1,0);
            var handle=b.GetHicon();
            try{return (Icon)Icon.FromHandle(handle).Clone();}finally{DestroyIcon(handle);}
        }
    }
    public Labels() {
        Text="GitHub 中文助手 2.0 · 界面译文";
        AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;
        ShowInTaskbar=false;TopMost=false;DoubleBuffered=true;StartPosition=FormStartPosition.Manual;
        BackColor=Color.Fuchsia; TransparencyKey=Color.Fuchsia;
        badge=MakeIcon(); Icon=badge;
        var menu=new ContextMenuStrip();
        var toggle=menu.Items.Add("暂停中文显示");
        EventHandler pause=(s,e)=>{paused=!paused;toggle.Text=paused?"恢复中文显示":"暂停中文显示";tray.Text=paused?"GitHub 中文助手 · 已暂停":"GitHub 中文助手 · 已启用";};
        toggle.Click+=pause;
        var colors=menu.Items.Add("切换为浅色标签");
        colors.Click+=(s,e)=>{light=!light;colors.Text=light?"切换为深色标签":"切换为浅色标签";Invalidate();};
        menu.Items.Add("退出中文助手",null,(s,e)=>{stop=true;Application.ExitThread();});
        tray=new NotifyIcon{Icon=badge,Text="GitHub 中文助手 · 已启用",ContextMenuStrip=menu,Visible=true};
        tray.DoubleClick+=pause;
        clock.Interval=30;clock.Tick+=(s,e)=>RefreshOverlay();clock.Start();
        var t=new Thread(Watch);t.IsBackground=true;t.SetApartmentState(ApartmentState.MTA);t.Start();
    }
    public void Finish(){stop=true;clock.Stop();tray.Visible=false;tray.Dispose();Dispose();}
    static bool Same(Frame a,Frame b){
        if(a==null||b==null||a.target!=b.target||a.scale!=b.scale||a.marks.Count!=b.marks.Count)return false;
        for(int i=0;i<a.marks.Count;i++){
            Mark m=a.marks[i],n=b.marks[i];
            if(m.box!=n.box||m.zh!=n.zh||m.role!=n.role||m.side!=n.side||m.heading!=n.heading)return false;
        }
        return true;
    }
    void RefreshOverlay(){
        var f=frame;
        if(paused||f==null||!CanShow(f.target)||f.marks.Count==0||
              unchecked(Environment.TickCount-f.time)>3000){
            if(Visible)Hide();shown=null;return;
        }
        var now=BoundsOf(f.target);
        if(now.Size!=f.area.Size){if(Visible)Hide();shown=null;return;}
        // Follow the target in the normal z-order, even when another app has focus.
        var above=GetWindow(f.target,3);
        bool redraw=!Visible||!Same(shown,f);
        shown=f;
        if(!Visible){
            Bounds=now;Show();
            above=GetWindow(f.target,3);
        }
        if(above!=Handle||Bounds!=now)
            SetWindowPos(Handle,above==Handle?IntPtr.Zero:above,now.X,now.Y,now.Width,now.Height,
                0x10u|0x200u|(above==Handle?4u:0u));
        if(redraw)Invalidate();
    }
    IntPtr Locate(){
        IntPtr h=GetForegroundWindow();
        try{if(CanShow(h)&&Target(h))return h;}catch(Exception){}
        var last=frame;
        if(last!=null&&CanShow(last.target)&&Target(last.target))return last.target;
        foreach(var p in System.Diagnostics.Process.GetProcessesByName("github")){
            using(p){try{h=p.MainWindowHandle;if(CanShow(h)&&Target(h))return h;}catch(Exception){}}
        }
        return IntPtr.Zero;
    }
    void Watch(){
        while(!stop){
            try {
                IntPtr h=paused?IntPtr.Zero:Locate();
                if(h!=IntPtr.Zero){
                    R rect=BoundsOf(h);
                    if(rect.Width>240&&rect.Height>180){
                        var f=Collect(h,rect);
                        if(rect==BoundsOf(h))frame=f;
                    }else frame=null;
                }else frame=null;
            }catch(Exception){ /* A transient UIA refresh must not erase a valid frame. */ }
            var last=frame;
            Thread.Sleep(last==null?400:last.target==GetForegroundWindow()?220:850);
        }
    }
    // Check the length only for known, non-password placeholder fields.
    // No user text is persisted or passed to the dictionary.
    static bool EmptyEdit(A field){
        try{
            if(field.Current.IsPassword)return false;
            object pattern;
            if(field.TryGetCurrentPattern(ValuePattern.Pattern,out pattern))
                return string.IsNullOrEmpty(((ValuePattern)pattern).Current.Value);
            if(!field.TryGetCurrentPattern(TextPattern.Pattern,out pattern))return false;
            var range=((TextPattern)pattern).DocumentRange;
            return range.CompareEndpoints(System.Windows.Automation.Text.TextPatternRangeEndpoint.Start,range,
                System.Windows.Automation.Text.TextPatternRangeEndpoint.End)==0;
        }catch(Exception){return false;}
    }
    static string Hint(string n){
        switch(n){
            case "Message":return "可输入中文或粘贴链接。/ 命令　& 会话　# 问题";
            case "Search settings":return "搜索设置…";
            case "Search integrations":return "搜索 MCP 服务、插件、技能等…";
            case "Search automations":return "搜索自动任务…";
            case "Automation goal":return "想自动完成什么任务？";
            case "Repository name":return "项目名称，例如 my-project";
            case "Description (optional)":return "填写一段简短的仓库说明";
            default:return null;
        }
    }
    Frame Collect(IntPtr h,R bounds){
        var f=new Frame{target=h,area=bounds,scale=Math.Max(1,GetDpiForWindow(h)/96f)};
        var request=new CacheRequest();request.TreeScope=TreeScope.Element;
        request.Add(A.NameProperty);request.Add(A.BoundingRectangleProperty);request.Add(A.ControlTypeProperty);
        request.Add(A.IsOffscreenProperty);
        request.AutomationElementMode=AutomationElementMode.Full;
        var conds=new List<Condition>();
        foreach(CT c in new CT[]{CT.Button,CT.Text,CT.MenuItem,CT.RadioButton,CT.TabItem,CT.TreeItem,CT.ToolTip,CT.Edit,CT.ComboBox})
            conds.Add(new PropertyCondition(A.ControlTypeProperty,c));
        var root=A.FromHandle(h);
        AutomationElementCollection els;
        using(request.Activate())els=root.FindAll(TreeScope.Descendants,new OrCondition(conds.ToArray()));
        bool settings=false;
        var seen=new HashSet<string>();
        foreach(A e in els){
            var v=e.Cached;if(v.IsOffscreen)continue;
            string n=v.Name;if(n=="Close dialog")settings=true;
        }
        foreach(A e in els){
            var v=e.Cached;if(v.IsOffscreen)continue;
            string n=v.Name;if(String.IsNullOrEmpty(n)||n.Length>500)continue;
            n=n.Trim();
            if(n.StartsWith("New session, Ctrl")||n.StartsWith("New chat, Ctrl"))continue;
            if(v.ControlType==CT.TreeItem&&n!="No sessions yet"&&n!="No projects yet")continue;
            if(v.ControlType==CT.Text&&(n.Contains("Ctrl +")||n.Contains("Ctrl+")))continue;
            if(n.StartsWith("Repository: ") || n.StartsWith("Toggle sessions for "))continue;
            var r=v.BoundingRectangle;
            if(r.IsEmpty||r.Width<8||r.Height<7||r.Height>225*f.scale)continue;
            R b=new R((int)Math.Round(r.X)-bounds.X,(int)Math.Round(r.Y)-bounds.Y,
                (int)Math.Round(r.Width),(int)Math.Round(r.Height));
            if(b.Top<6||b.Bottom>bounds.Height||b.Left<0||b.Right>bounds.Width+1)continue;
            if(v.ControlType==CT.Edit){
                string hint=Hint(n);if(hint==null||!EmptyEdit(e))continue;
                int x=(int)(f.scale*(n.StartsWith("Search ")?16:3));
                int line=(int)(f.scale*20);
                b=new R(b.X+x,b.Y+Math.Max(0,Math.Min((int)(3*f.scale),(b.Height-line)/2)),
                    b.Width-x-(int)(f.scale*8),line);
                f.marks.Add(new Mark{box=b,zh=hint,role=8});continue;
            }
            if(v.ControlType==CT.ComboBox&&!n.StartsWith("Filter by type: "))continue;
            int role=0;
            if(n.StartsWith("Mode: ")||n.StartsWith("Default, model and reasoning"))role=2;
            if(n.StartsWith("Environment: ")||n.StartsWith("Workspace: "))role=3;
            string zh=translator.Get(n);if(zh==null)continue;
            zh=zh.Replace("\\n","\n");
            bool side=!settings&&b.X<95*f.scale&&b.Width<410*f.scale;
            bool heading=n=="Projects"||n=="Sessions";
            if(v.ControlType==CT.Button&&side&&b.Width>110*f.scale&&!heading)role=1;
            if(v.ControlType==CT.MenuItem)role=4;
            if(v.ControlType==CT.Button&&b.Height>=62*f.scale&&n.EndsWith("."))role=5;
            if(zh.Contains("\n"))role=9;
            if(n.StartsWith("Connect ")||n.StartsWith("Install: ")||n=="Add extension")role=3;
            if(settings&&v.ControlType==CT.Button&&b.Width>=144*f.scale&&b.X<bounds.Width/2&&
                (n=="General"||n=="Accounts"||n=="Themes"||n=="Accessibility"||n=="Computer Use"||n=="Voice dictation"||
                n=="Customize"||n=="Model providers"||n=="Experimental"||n=="Environments"||n=="Sessions"))role=1;
            if(v.ControlType==CT.Button && b.Width<=48*f.scale && n.Length>5)continue;
            if(v.ControlType==CT.Button && b.Width<=44*f.scale && b.Height>=18*f.scale && n!="New" && role==0)continue;
            if(v.ControlType==CT.Button && n=="Add a README")continue;
            if(v.ControlType==CT.Button && b.Width<33*f.scale && role==0)continue;
            if(v.ControlType==CT.Text&&!side&&role==0)role=6;
            if(v.ControlType==CT.Button && n=="Computer Use Preview")role=10;
            if(v.ControlType==CT.Button && n=="View release")role=7;
            if(b.Width<20*f.scale&&n.Length>6)continue;
            if(n=="Private"||n=="Public"){if(v.ControlType!=CT.RadioButton)continue;}
            if(b.Height>65*f.scale&&v.ControlType==CT.Button&&role!=5&&role!=9)continue;
            if(n=="Settings"||n=="Search"||n=="Close"||n=="Back"||n=="Send"||n=="Remove"||n=="Stop"){
                if(v.ControlType==CT.Button&&b.Width<48*f.scale)continue;
            }
            if(v.ControlType==CT.RadioButton||v.ControlType==CT.CheckBox)role=3;
            if(b.Width>bounds.Width*.8&&b.Height>50*f.scale)continue;
            if(!seen.Add(b.X+";"+b.Y+";"+n))continue;
            f.marks.Add(new Mark{box=b,zh=zh,side=side,role=role,heading=heading});
        }
        f.time=Environment.TickCount;return f;
    }
    protected override void OnPaint(PaintEventArgs e){
        var f=shown;if(f==null)return;
        var g=e.Graphics;float z=f.scale;
        using(var font=new Font("Microsoft YaHei UI",12.2f*z,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var small=new Font("Microsoft YaHei UI",10.8f*z,FontStyle.Regular,GraphicsUnit.Pixel)){
            foreach(var m in f.marks){
                R b=m.box;int w=b.Width,h=b.Height;
                int pad=(int)(z*(m.role==1||m.role==10?32:m.role==3?21:m.role==4?29:m.role==5||m.role==9?13:0));
                bool full=m.role==1||m.role==4||m.role==10;
                if(m.role==5){b.Y+=h/2-3;b.Height=h/2-(int)(4*z);b.Width-=(int)(6*z);}
                else if(m.role==9){b.Y+=(int)(7*z);b.Height-=(int)(14*z);b.Width-=(int)(10*z);}
                else if(m.role==4&&h>42*z){b.Y+=(int)(3*z);b.Height-=(int)(6*z);}
                else if(m.role==6&&h>=29*z){b.Height=h;}
                else if(h>24*z){b.Height=(int)(21*z);b.Y+=(h-b.Height)/2;}
                else if(h<18*z){b.Height=(int)(18*z);b.Y-=(b.Height-h)/2;}
                b.X+=pad;b.Width-=pad;
                if(full)b.Width=Math.Min(b.Width-(int)(6*z),(int)((m.role==4?365:m.role==10?205:156)*z));
                if(b.Width<12*z)continue;
                bool muted=m.role==8||m.heading||m.zh.StartsWith("暂无")||m.zh.StartsWith("Copilot");
                Color bg=light?Color.FromArgb(246,248,250):m.side||m.role==3?Color.FromArgb(21,27,35):m.role==6||m.role==1?Color.FromArgb(1,4,9):Color.FromArgb(13,17,23);
                if((m.zh=="创建仓库"||m.zh=="添加 GitHub 仓库"||m.role==7)&&m.role!=4)bg=Color.FromArgb(35,134,54);
                Color fg=light&&bg.R>200?Color.FromArgb(31,35,40):muted?Color.FromArgb(159,178,196):Color.FromArgb(230,237,243);
                var fo=muted||b.Width<m.zh.Length*12*z?small:font;
                bool left=full||m.side||m.role==5||m.role==6||m.role==8||m.role==9||m.zh.Length>12;
                if(!full&&m.role!=5&&b.Width<fo.Size*m.zh.Length&&b.Width>19*z){
                    int plus=Math.Min((int)(12*z),(int)(fo.Size*m.zh.Length)-b.Width);
                    if(!left)b.X-=plus/2;b.Width+=plus;
                }
                using(var brush=new SolidBrush(bg))g.FillRectangle(brush,b);
                var flags=TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|
                    (left?TextFormatFlags.Left:TextFormatFlags.HorizontalCenter);
                if(m.role==5||m.role==9||b.Height>26*z)flags|=TextFormatFlags.WordBreak;
                else flags|=TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine;
                TextRenderer.DrawText(g,m.zh,fo,b,fg,bg,flags);
            }
        }
    }
    sealed class Welcome : Form {
        protected override bool ShowWithoutActivation {get{return true;}}
        public Welcome(){
            Text="GitHub 中文助手 2.0";Font=new Font("Microsoft YaHei UI",10);
            ClientSize=new Size(372,134);FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;
            ShowInTaskbar=true; StartPosition=FormStartPosition.CenterScreen;
            BackColor=Color.FromArgb(21,27,35);ForeColor=Color.White;
            Controls.Add(new Label{Text="中文助手已开启",AutoSize=true,Left=20,Top=15,Font=new Font(Font.FontFamily,14,FontStyle.Bold),ForeColor=Color.Aquamarine});
            Controls.Add(new Label{Text="切换到 GitHub Copilot 就能看到中文标签。\n右键点击托盘中的「中」可暂停或退出。\n此提示会自动关闭。",AutoSize=true,Left=22,Top=53});
        }
    }
    void WelcomeUser(){
        var window=new Welcome();window.Icon=badge;window.Show();
        var countdown=new System.Windows.Forms.Timer();countdown.Interval=9000;
        countdown.Tick+=(s,e)=>{countdown.Stop();if(!window.IsDisposed)window.Close();countdown.Dispose();};
        countdown.Start();
    }
    [STAThread] static void Main(){

        bool first;using(var guard=new Mutex(true,@"Local\CampusCopilotChineseLabels_v1",out first)){
            if(!first)return;
            SetProcessDpiAwarenessContext((IntPtr)(-4));Application.EnableVisualStyles();
            var app=new Labels();
            try{app.WelcomeUser();Application.Run();}finally{app.Finish();}
        }
    }
}

