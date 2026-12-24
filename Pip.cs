using System;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
[assembly: System.Reflection.AssemblyTitle("StarRailPiP")]
[assembly: System.Reflection.AssemblyVersion("1.2.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.2.0.0")]
class Pip:Form {
 [DllImport("user32")] static extern IntPtr GetForegroundWindow();
 IntPtr lastFocus;
 int ticks;
 void CheckFocus(){
   var focus=GetForegroundWindow();
   if(drag)return;
   if(focus!=lastFocus||++ticks>=10)RefreshView();
 }
 [StructLayout(LayoutKind.Sequential)] struct Rect {public int l,t,r,b;}
 [StructLayout(LayoutKind.Sequential)] struct Props {public uint flags;public Rect dest,src;public byte opacity;public int visible,client;}
 [DllImport("dwmapi")] static extern int DwmRegisterThumbnail(IntPtr d,IntPtr s,out IntPtr h);
 [DllImport("dwmapi")] static extern int DwmUnregisterThumbnail(IntPtr h);
 [DllImport("dwmapi")] static extern int DwmQueryThumbnailSourceSize(IntPtr h,out Size s);
 [DllImport("dwmapi")] static extern int DwmUpdateThumbnailProperties(IntPtr h,ref Props p);
 [DllImport("user32")] static extern bool SetProcessDPIAware();
 [DllImport("user32")] static extern bool IsIconic(IntPtr w);
 [DllImport("user32")] static extern bool SetLayeredWindowAttributes(IntPtr w,uint key,byte a,uint f);


 [DllImport("user32")] static extern bool SetWindowPos(IntPtr w,IntPtr after,int x,int y,int cx,int cy,uint flags);
 protected override bool ShowWithoutActivation {get{return true;}}
 protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x80800A0;return p;}}
 Timer timer=new Timer();
 IntPtr source,thumb; int width=384,corner=0; bool enabled=true;
 string cfg=Path.Combine(Application.StartupPath,"settings.txt");
 static IntPtr Find(string name){
 foreach(var p in Process.GetProcessesByName(name))using(p){try{var h=p.MainWindowHandle;if(h!=IntPtr.Zero)return h;}catch(InvalidOperationException){}}
 return IntPtr.Zero;
 }
 [DllImport("user32")] static extern int GetWindowLong(IntPtr h,int index);
 [DllImport("user32")] static extern int SetWindowLong(IntPtr h,int index,int value);
 bool editing,drag;
 Point origin,position;
 Rectangle start,screen;
 int dx,dy;
 double ratio=0.5625;

 void Edit(bool on){
   Finish(); editing=on;
   int style=GetWindowLong(Handle,-20);
   SetWindowLong(Handle,-20,on?style&~32:style|32);
   BackColor=on?Color.DeepSkyBlue:Color.Black;

   Cursor=Cursors.Default;
   if(on)enabled=true;
   RefreshView();
 }
 Form panel=new Form();
 readonly CheckBox onlyGame=new CheckBox();
 readonly string modeFile=Path.Combine(Application.StartupPath,"mode.txt");
 Label status=new Label(),info=new Label();
 Button adjust,commit,toggle;
 int oldWidth,oldCorner;Point oldPos;
 Button Make(string title,int x,int w,bool primary){
   var b=new Button{Text=title,Bounds=new Rectangle(x,136,w,39),FlatStyle=FlatStyle.Flat,BackColor=primary?Color.FromArgb(39,91,198):Color.FromArgb(235,240,249),ForeColor=primary?Color.White:Color.FromArgb(29,55,95)};
   b.FlatAppearance.BorderSize=0;panel.Controls.Add(b);return b;
 }
 void Setup(){
   panel.Text="星铁画中画";panel.Icon=SystemIcons.Application;panel.Font=new Font("Microsoft YaHei UI",10);
   panel.FormBorderStyle=FormBorderStyle.FixedSingle;panel.MaximizeBox=false;
   panel.StartPosition=FormStartPosition.CenterScreen;panel.BackColor=Color.White;
   panel.ClientSize=new Size(422,194);
   status.Bounds=new Rectangle(19,14,390,34);status.Font=new Font(panel.Font.FontFamily,12,FontStyle.Bold);
   status.ForeColor=Color.FromArgb(25,53,98);info.Bounds=new Rectangle(20,50,390,36);info.ForeColor=Color.FromArgb(66,83,105);
   panel.Controls.AddRange(new Control[]{status,info,onlyGame});
   onlyGame.Bounds=new Rectangle(22,88,375,32);
   onlyGame.Text="仅在原神前台显示";
   onlyGame.Checked=true;
   try{if(File.Exists(modeFile))onlyGame.Checked=File.ReadAllText(modeFile).Trim()!="work";}
   catch(IOException){}catch(UnauthorizedAccessException){}
   onlyGame.Click+=(s,e)=>{
     try{File.WriteAllText(modeFile,onlyGame.Checked?"game":"work");}
     catch(Exception ex){onlyGame.Checked=!onlyGame.Checked;MessageBox.Show(panel,ex.Message,"模式保存失败");}
     RefreshView();
   };
   adjust=Make("调整",20,79,false);commit=Make("保存",109,79,true);
   var reset=Make("恢复默认",198,96,false);toggle=Make("隐藏预览",304,98,false);
   reset.Click+=(s,e)=>{
     if(!Persist("384,0,0,0"))return;
     width=384;corner=0;position=Point.Empty;enabled=true;Edit(false);
   };
   adjust.Click+=(s,e)=>{
     if(editing){CancelEdit();return;}
     oldWidth=width;oldCorner=corner;oldPos=position;Edit(true);
   };
   commit.Click+=(s,e)=>{
     if(Persist(width+","+corner+","+position.X+","+position.Y))Edit(false);
   };
   toggle.Click+=(s,e)=>{enabled=!enabled;RefreshView();};
   panel.Shown+=(s,e)=>panel.BeginInvoke((Action)(()=>ShowWindow(panel.Handle,9)));
   panel.Resize+=(s,e)=>{if(panel.WindowState==FormWindowState.Minimized&&editing)CancelEdit();};
   panel.Activated+=(s,e)=>panel.TopMost=true;
   panel.Deactivate+=(s,e)=>panel.TopMost=false;
 }
 bool Persist(string value){
   try{File.WriteAllText(cfg,value);return true;}
   catch(Exception ex){MessageBox.Show(panel,ex.Message,"保存失败");return false;}
 }
 void CancelEdit(){Finish();width=oldWidth;corner=oldCorner;position=oldPos;Edit(false);}
 void UpdatePanel(string msg){
   status.Text=msg;
   info.Text=editing?"拖动画面移动，拖动边缘或四角等比例缩放。":onlyGame.Checked?"游戏模式 · 取消勾选可在办公软件中预览。":"工作模式 · 切回崩铁自动隐藏，离开后恢复。";
   adjust.Text=editing?"取消":"调整";adjust.Enabled=editing||(enabled&&source!=IntPtr.Zero&&!IsIconic(source));
   commit.Enabled=editing&&Visible;toggle.Enabled=!editing;toggle.Text=enabled?"隐藏预览":"显示预览";
 }
 void Edge(Point p){
   dx=p.X<15?-1:p.X>=Width-15?1:0;
   dy=p.Y<15?-1:p.Y>=Height-15?1:0;
   Cursor=dx==0?(dy==0?Cursors.SizeAll:Cursors.SizeNS):dy==0?Cursors.SizeWE:dx==dy?Cursors.SizeNWSE:Cursors.SizeNESW;
 }
 protected override void OnMouseDown(MouseEventArgs e){
   if(!editing)return;
   if(e.Button!=MouseButtons.Left)return;
   Edge(e.Location);start=Bounds;origin=Control.MousePosition;drag=true;Capture=true;
 }
 protected override void OnMouseMove(MouseEventArgs e){
   if(!editing)return;
   if(!drag){Edge(e.Location);return;}
   MoveTo(Control.MousePosition);
 }
 void MoveTo(Point pt){
   int x=pt.X-origin.X,y=pt.Y-origin.Y;
   corner=-1;
   if(dx==0&&dy==0)position=new Point(start.Left+x,start.Top+y);
   else{
     int change=dx==0?(int)Math.Round(y*dy/ratio):dy==0?x*dx:(int)Math.Round((x*dx+y*dy*ratio)/(1+ratio*ratio));
     int maxW=dx<0?start.Right-screen.Left:screen.Right-start.Left;
     int maxH=dy<0?start.Bottom-screen.Top:screen.Bottom-start.Top;
     width=Math.Min(Math.Min(maxW,(int)Math.Round(maxH/ratio)),Math.Max(160,start.Width+change));
     position=new Point(dx<0?start.Right-width:start.Left,dy<0?start.Bottom-(int)Math.Round(width*ratio):start.Top);
   }
   DrawView();
 }
 void Finish(){if(!drag)return;drag=false;Capture=false;}
 protected override void OnMouseUp(MouseEventArgs e){Finish();}
 protected override void OnMouseCaptureChanged(EventArgs e){if(!Capture)Finish();}
 void ClearThumb(){if(thumb!=IntPtr.Zero)DwmUnregisterThumbnail(thumb);thumb=IntPtr.Zero;}
 Pip(){
 try{var a=File.ReadAllText(cfg).Split(',');int x=int.Parse(a[0]),y=int.Parse(a[1]);if(y==-1)position=new Point(int.Parse(a[2]),int.Parse(a[3]));if(x>=160&&x<=32768&&y>=-1&&y<=3){width=x;corner=y;}}catch(Exception){}
 Text="星铁画中画";FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;TopMost=true;BackColor=Color.Black;
 SetLayeredWindowAttributes(Handle,0,255,2);

 Setup();
 timer.Interval=100;timer.Tick+=(s,e)=>CheckFocus();timer.Start();RefreshView();
 }
 void Pause(string msg){Hide();UpdatePanel(msg);}
 void RefreshView(){
 ticks=0;lastFocus=GetForegroundWindow();
 var h=Find("StarRail");
 if(h!=source){ClearThumb();source=h;}
 if(!enabled){Pause("已隐藏");return;}
 if(h==IntPtr.Zero){Pause("等待崩铁启动");return;}
 if(IsIconic(h)){Pause("请还原崩铁窗口");return;}
 var g=Find("YuanShen");if(g==IntPtr.Zero||g!=lastFocus){
   var other=Find("GenshinImpact");if(g==IntPtr.Zero||other==lastFocus&&other!=IntPtr.Zero)g=other;
 }
 bool gameActive=g!=IntPtr.Zero && lastFocus==g && !IsIconic(g);
 bool arranging=editing && panel.IsHandleCreated && (lastFocus==panel.Handle||lastFocus==Handle);
 if(lastFocus==h){Pause("正在操作崩铁，预览已暂停");return;}
 if(onlyGame.Checked&&!gameActive&&!arranging){Pause(editing?"调整已暂停，切回控制窗口继续":g==IntPtr.Zero?"等待原神启动":"等待切回原神");return;}
 if(thumb==IntPtr.Zero && DwmRegisterThumbnail(Handle,h,out thumb)!=0){Pause("注册失败，正在重试");return;}
 Size size;
 if(DwmQueryThumbnailSourceSize(thumb,out size)!=0||size.Width<=0){ClearThumb();Pause("等待画面");return;}

 screen=Screen.FromHandle(g==IntPtr.Zero?h:g).Bounds;
 ratio=size.Height>0?(double)size.Height/size.Width:0.5625;
 DrawView();
 }
 void DrawView(){
 var b=screen;
 int w=Math.Min(width,Math.Min(b.Width,(int)(b.Height/ratio))),height=Math.Max(1,(int)Math.Round(w*ratio));
 Point loc=corner<0?position:new Point(corner%2==0?b.Left+20:b.Right-w-20,corner<2?b.Bottom-height-b.Height/13:b.Top+20);
 loc.X=Math.Max(b.Left,Math.Min(loc.X,b.Right-w));
 loc.Y=Math.Max(b.Top,Math.Min(loc.Y,b.Bottom-height));
 Bounds=new Rectangle(loc,new Size(w,height));
 if(corner<0)position=loc;
 int pad=editing?3:0;
 Props p=new Props{flags=29,dest=new Rect{l=pad,t=pad,r=w-pad,b=height-pad},opacity=255,visible=1,client=1};
 if(DwmUpdateThumbnailProperties(thumb,ref p)!=0){ClearThumb();Pause("更新失败，正在重试");return;}
 if(!Visible)Show();
 if(!panel.TopMost)SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,19);
 UpdatePanel((editing?"调整中":"已锁定")+"    "+w+" × "+height+"    ("+Left+", "+Top+")");
 }
 [DllImport("user32")] static extern bool ShowWindow(IntPtr h,int mode);
 [DllImport("user32")] static extern bool SetForegroundWindow(IntPtr h);
 [STAThread] static void Main(){
 bool first;using(var mutex=new System.Threading.Mutex(true,"StarRailPiP_Local_01",out first)){
 if(!first){
   using(var me=Process.GetCurrentProcess())
   foreach(var p in Process.GetProcessesByName(me.ProcessName))using(p){
     if(p.Id!=me.Id&&p.MainWindowTitle=="星铁画中画"){
       ShowWindow(p.MainWindowHandle,9);SetForegroundWindow(p.MainWindowHandle);break;
     }
   }
   return;
 }SetProcessDPIAware();Application.EnableVisualStyles();
 using(var app=new Pip()){try{Application.Run(app.panel);}finally{app.timer.Dispose();app.ClearThumb();app.panel.Dispose();}}

 }}
}
