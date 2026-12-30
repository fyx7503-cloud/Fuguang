using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
[assembly: AssemblyTitle("浮光 · 在线播放器")]
[assembly: AssemblyVersion("1.0.0.0")]
class Start {
#if TEST
 public static string Data=Path.GetFullPath("profile");
#else
 public static string Data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FuguangPlayer");
#endif
 public static Stream Read(string id) => Assembly.GetExecutingAssembly().GetManifestResourceStream(id);
 public static byte[] Bytes(string id){using(var s=Read(id))using(var ms=new MemoryStream()){s.CopyTo(ms);return ms.ToArray();}}
 public static string LoaderPath=Path.Combine(Data,"SDK-1.0.3967.48");
 public static void Prepare(){
   Directory.CreateDirectory(LoaderPath);
   var path=Path.Combine(LoaderPath,"WebView2Loader.dll");
   byte[] data=Bytes("WebView2Loader.dll");
   if(!File.Exists(path)||!File.ReadAllBytes(path).SequenceEqual(data)) File.WriteAllBytes(path,data);
 }
 [STAThread] static void Main(){
   AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>{
     var name=new AssemblyName(e.Name).Name;
     if(name=="Microsoft.Web.WebView2.Core"||name=="Microsoft.Web.WebView2.Wpf")return Assembly.Load(Bytes(name+".dll"));return null;
   };
   try{Run();}catch(Exception e){
#if TEST
   Console.WriteLine(e);Environment.ExitCode=1;
#else
   MessageBox.Show("启动失败，请检查本地应用数据目录是否可用。\n"+e.GetBaseException().Message,"浮光");
#endif
   }
 }
 [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
 static void Run(){
   bool first;
   using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,
#if TEST
     @"Local\FuguangTest-v1",
#else
     @"Local\FuguangPlayer-v1",
#endif
     out first)){
    if(!first){signal.Set();return;}
    Prepare();
    var app=new Application();
    var p=new Player();
    var reg=ThreadPool.RegisterWaitForSingleObject(signal,(o,time)=>app.Dispatcher.BeginInvoke(new Action(p.ShowAgain)),null,-1,false);
    app.Run(p.win);reg.Unregister(null);
   }
 }
}
partial class Player {
 [DllImport("user32",SetLastError=true)] static extern bool RegisterHotKey(IntPtr handle,int id,uint mods,uint vk);
 [DllImport("user32")] static extern bool UnregisterHotKey(IntPtr handle,int id);
 [DllImport("user32")] static extern bool SetForegroundWindow(IntPtr handle);
 public Window win;
 IntPtr hwnd;
 int currentId=0;
 int mods=3,key=72,choiceMods,choiceKey;
 bool auto=true,hidden,editing,active,full;
 string config=Path.Combine(Start.Data,"settings.txt");
 WindowState previous;
 T Get<T>(string name) where T:class => (T)win.FindName(name);
 Button B(string name)=>Get<Button>(name);
 void On(string name,Action f){B(name).Click+=(s,e)=>f();}
 void Visible(string name,bool v){Get<UIElement>(name).Visibility=v?Visibility.Visible:Visibility.Collapsed;}
 Brush Color(string value)=> (Brush)new BrushConverter().ConvertFromString(value);
 void Alert(string message){ Get<TextBlock>("Message").Text=message;Visible("Notice",!string.IsNullOrEmpty(message));}
 TextBox url,address;
 public Player(){
   using(var x=Start.Read("Main.xaml"))win=(Window)XamlReader.Load(x);
   var ico=BitmapFrame.Create(Start.Read("light.ico"),BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
   win.Icon=ico;
   Get<Image>("Logo").Source=BitmapFrame.Create(Start.Read("light.ico"),BitmapCreateOptions.None,BitmapCacheOption.OnLoad).Decoder.Frames.Last();
   Get<Border>("Landscape").Background=new ImageBrush(BitmapFrame.Create(Start.Read("dusk.jpg"),BitmapCreateOptions.None,BitmapCacheOption.OnLoad)){Stretch=Stretch.UniformToFill};
   InputMethod.SetIsInputMethodEnabled(B("Save"),false);
   url=Get<TextBox>("Url");address=Get<TextBox>("Address");
   url.TextChanged+=(s,e)=>{Visible("Hint",url.Text.Length==0);B("Paste").Content=url.Text.Length==0?"粘贴":"清空";};
   url.GotKeyboardFocus+=(s,e)=>Get<Border>("UrlFrame").BorderBrush=Color("#CD9D84");
   url.LostKeyboardFocus+=(s,e)=>Get<Border>("UrlFrame").BorderBrush=Color("#3B495D");
   foreach(TextBox box in new[]{url,address})box.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){e.Handled=true;Open(box.Text);}};
   address.GotKeyboardFocus+=(s,e)=>address.SelectAll();
   address.PreviewMouseLeftButtonDown+=(s,e)=>{if(!address.IsKeyboardFocusWithin){e.Handled=true;address.Focus();}};
   On("Paste",()=>{try{if(url.Text.Length>0)url.Clear();else url.Text=Clipboard.GetText().Trim();url.Focus();url.CaretIndex=url.Text.Length;}catch{Alert("暂时无法读取剪贴板，请按 Ctrl + V 粘贴。");}});
   On("Play",()=>Open(url.Text)); On("Go",()=>Open(address.Text));On("Home",Home);
   On("Reload",()=>{if(core!=null){Alert("");core.Reload();}else Open(address.Text);});
   On("Back",()=>{if(core!=null&&core.CanGoBack){goingBack=true;core.GoBack();}else Home();});
   On("Dismiss",()=>Alert(""));
   On("Quit",()=>win.Close());On("Min",()=>win.WindowState=WindowState.Minimized);
   On("Max",Maximize);On("Pin",()=>{win.Topmost=!win.Topmost;B("Pin").Foreground=Color(win.Topmost?"#FFBD91":"#CBD4E4");B("Pin").ToolTip=win.Topmost?"取消置顶":"窗口置顶";});
   Get<Grid>("Top").MouseLeftButtonDown+=(s,e)=>{
    if(e.OriginalSource!=s)return;
    if(e.ClickCount==2)Maximize();
    else if(e.LeftButton==MouseButtonState.Pressed)win.DragMove();
   };
   win.StateChanged+=(s,e)=>Get<Border>("Frame").Margin=new Thickness(win.WindowState==WindowState.Maximized?7:0);
   win.SizeChanged+=(s,e)=>{Visible("KeyLabel",win.ActualWidth>565);if(active)Layout();};
   On("Hide",Toggle);On("Edit",Edit);On("Keys",Edit);
   On("Reset",()=>Candidate(3,72)); On("Cancel",EndEdit);On("Save",Commit);
   On("Auto",()=>{auto=!auto;DrawKeys();Persist();});
   win.PreviewKeyDown+=Capture;
   win.SourceInitialized+=(s,e)=>{
     hwnd=new WindowInteropHelper(win).Handle;
     HwndSource.FromHwnd(hwnd).AddHook(Proc);
     ReadConfig();
     if(!Assign(mods,key)){
       if(Assign(3,72)||Assign(3,74)||Assign(6,119))Alert("原快捷键被占用，当前改用 "+Label(mods,key)+"。可在左下角重新设置。");
       else Alert("快捷键被占用，请在左下角设置新的组合键。");
     }
     DrawKeys();
   };
   win.Closed+=(s,e)=>{if(currentId!=0)UnregisterHotKey(hwnd,currentId);Stop();};
   win.ContentRendered+=(s,e)=>{if(!active&&!editing)url.Focus();};
#if TEST
   SetupTest();
#endif
 }
 void Maximize(){win.WindowState=win.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;}
 IntPtr Proc(IntPtr h,int msg,IntPtr id,IntPtr l,ref bool handled){
   if(msg==0x312&&currentId!=0&&id.ToInt32()==currentId){handled=true;Toggle();}
   return IntPtr.Zero;
 }
 void Toggle(){
   if(hidden||win.WindowState==WindowState.Minimized){ShowAgain();return;}
   if(currentId==0){Alert("请先设置一个可用的唤回快捷键。");Edit();return;}
   hidden=true;
   if(core!=null){try{core.IsMuted=true;}catch{}}
   win.Hide();
   if(editing)EndEdit();
   Media(true);
 }
 public void ShowAgain(){
   bool wasHidden=hidden; hidden=false;
   win.Show();
   ReleaseWait();
   if(win.WindowState==WindowState.Minimized)win.WindowState=WindowState.Normal;
   if(wasHidden){
     Media(false);
     if(core!=null){try{core.IsMuted=!active;}catch{}}
   }
#if !TEST
   win.Activate();SetForegroundWindow(hwnd);
#endif
 }
 void ReadConfig(){
   try{var v=File.ReadAllLines(config);int m=int.Parse(v[0]),k=int.Parse(v[1]);if(Valid(m,k)){mods=m;key=k;}auto=v[2]=="1";}catch{}
 }
 void Persist(){
   try{File.WriteAllLines(config,new[]{mods.ToString(),key.ToString(),auto?"1":"0"});}
   catch{Alert("设置暂时无法写入磁盘，本次运行仍然有效。");}
 }
 bool Assign(int m,int k){
   if(currentId!=0&&mods==m&&key==k)return true;
   int next=currentId==201?202:201;
   if(!Valid(m,k)||!RegisterHotKey(hwnd,next,(uint)(m|0x4000),(uint)k))return false;
   if(currentId!=0)UnregisterHotKey(hwnd,currentId);
   currentId=next;mods=m;key=k;return true;
 }
 static bool Valid(int m,int k){
   if(m<0||m>15||k==123||k==0||k==27||k==9||k==13||k==8||k==46&&m==3||k==115&&(m&1)!=0)return false;
   if(k>=112&&k<=135)return true;
   return (m&11)!=0 && (k>=48&&k<=90||k>=96&&k<=111||k==32||k>=33&&k<=40||k>=186&&k<=192||k>=219&&k<=222||k==45||k==46);
 }
 string Label(int m,int k){
   var keys=new List<string>();
   if((m&2)!=0)keys.Add("Ctrl");if((m&1)!=0)keys.Add("Alt");if((m&4)!=0)keys.Add("Shift");if((m&8)!=0)keys.Add("Win");
   keys.Add(k>=48&&k<=57?((char)k).ToString():KeyInterop.KeyFromVirtualKey(k).ToString());
   return string.Join(" + ",keys);
 }
 void DrawKeys(){
   var caps=Get<StackPanel>("Caps");caps.Children.Clear();
   string label=currentId==0?"未设置":Label(mods,key);
   foreach(string name in label.Split(new[]{" + "},StringSplitOptions.None)){
     if(caps.Children.Count>0)caps.Children.Add(new TextBlock{Text="+",Foreground=Color("#8292AC"),Margin=new Thickness(5,0,5,0),VerticalAlignment=VerticalAlignment.Center});
     caps.Children.Add(new Border{CornerRadius=new CornerRadius(5),Padding=new Thickness(7,3,7,3),Background=Color("#233047"),BorderBrush=Color("#40506A"),BorderThickness=new Thickness(1),Child=new TextBlock{Text=name,Foreground=Color("#EBF1FF"),FontSize=12,FontFamily=new FontFamily("Segoe UI Semibold")}});
   }
   B("Hide").ToolTip="隐藏并静音  "+label;B("Keys").ToolTip="隐藏 / 唤回  "+label+"  ·  点击修改";
   Get<Border>("Track").Background=Color(auto?"#FFBD91":"#485675");
   var dot=Get<System.Windows.Shapes.Ellipse>("Dot");dot.Fill=Color(auto?"#35241C":"#E1EAFF");dot.HorizontalAlignment=auto?HorizontalAlignment.Right:HorizontalAlignment.Left;
 }
 void Edit(){
   if(editing){EndEdit();return;}
   editing=true;Visible("Editor",true);Alert("");Candidate(mods,key);if(web!=null)web.IsEnabled=false;B("Save").Focus();
 }
 void Candidate(int m,int k){choiceMods=m;choiceKey=k;Get<TextBlock>("Candidate").Text=Label(m,k);
   Get<TextBlock>("Guide").Text="按下新组合键（如 Ctrl + Shift + K）或单个 F1 ～ F11，再点保存。Esc 取消。";}
 void EndEdit(){editing=false;Visible("Editor",false);if(web!=null)web.IsEnabled=true;if(!hidden){if(active&&web!=null)web.Focus();else url.Focus();}}
 void Commit(){
   if(Assign(choiceMods,choiceKey)){DrawKeys();EndEdit();Persist();}
   else Get<TextBlock>("Guide").Text="这个快捷键被占用或由系统保留，请换一组。原设置仍然有效。";
 }
 void Capture(object sender,KeyEventArgs e){
   Key k=e.Key==Key.System?e.SystemKey:e.Key;
   if(!editing){
     if(k==Key.L&&Keyboard.Modifiers==ModifierKeys.Control){var b=active?address:url;b.Focus();b.SelectAll();e.Handled=true;}
     return;
   }
   e.Handled=true;
   if(k==Key.Escape){EndEdit();return;}
   if(k==Key.Enter){Commit();return;}
   if(k==Key.LeftShift||k==Key.RightShift||k==Key.LeftAlt||k==Key.RightAlt||k==Key.LeftCtrl||k==Key.RightCtrl||k==Key.LWin||k==Key.RWin)return;
   int v=KeyInterop.VirtualKeyFromKey(k),m=(int)Keyboard.Modifiers;
   if(Valid(m,v))Candidate(m,v);else Get<TextBlock>("Guide").Text="请使用 Ctrl、Alt 或 Win 搭配字母或数字，或单独使用 F1 ～ F11。";
 }
}
