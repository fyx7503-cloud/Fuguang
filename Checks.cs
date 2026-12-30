using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Controls;
partial class Player {
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int m,IntPtr w,IntPtr l);
 void Assert(bool value,string label){if(!value)throw new Exception(label);Console.WriteLine("PASS "+label);}
 void Snap(string f){
   win.UpdateLayout();
   var r=new RenderTargetBitmap((int)win.ActualWidth,(int)win.ActualHeight,96,96,PixelFormats.Pbgra32);
   r.Render(win);var p=new PngBitmapEncoder();p.Frames.Add(BitmapFrame.Create(r));using(var s=File.Create(f))p.Save(s);
 }
 void Hot(){SendMessage(hwnd,0x312,(IntPtr)currentId,(IntPtr)(mods+key*65536));}
 void SetupTest(){
   win.WindowStartupLocation=WindowStartupLocation.Manual;win.Left=-9000;win.Top=-9000;win.ShowActivated=false;win.ShowInTaskbar=false;
   win.Loaded+=async (s,e)=>{
     try{
       await Task.Delay(350);
       Snap("home.png");
       Console.WriteLine(Label(mods,key));
       Assert(currentId>0,"global registration");Assert(Extract("分享 https://example.org/v.mp4?a=5&b=4 其他")=="https://example.org/v.mp4?a=5&b=4","shared address");
       Assert(Extract("javascript:alert(1)")==null,"invalid address");
       Hot();Assert(!IsWindowVisible(hwnd)&&hidden,"hidden");Hot();Assert(IsWindowVisible(hwnd)&&!hidden,"restored");
       Edit();Candidate(6,75);Snap("edit.png");Commit();Assert(mods==6&&key==75,"custom hotkey");Hot();Hot();Assert(!hidden,"toggle after change");
       Assert(File.ReadAllLines(config)[0]=="6","saved user setting");
       if(RegisterHotKey(hwnd,220,0,119)){
         Assert(!Assign(0,119)&&mods==6&&key==75,"collision keeps previous shortcut");UnregisterHotKey(hwnd,220);
         Assert(Assign(0,119),"single F8");Hot();Hot();
       }
       Assert(Assign(3,72),"reset");Persist();DrawKeys();
       Hot();
       using(var child=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(AssemblyPath()){UseShellExecute=false,CreateNoWindow=true})){
        for(int i=0;i<30&&hidden;i++)await Task.Delay(100);
        Assert(!hidden&&IsWindowVisible(hwnd),"relaunch restores window");
       }
       if(Environment.GetEnvironmentVariable("FULL")!="1")return;
       await PlaybackCheck();
     }catch(Exception ex){Console.WriteLine(ex);Environment.ExitCode=1;}finally{win.Close();}
   };
 }
 static string AssemblyPath()=>System.Reflection.Assembly.GetExecutingAssembly().Location;
 async Task PlaybackCheck(){
   Open("https://player.test/index.html");
   Hot();await Task.Delay(700);Assert(!IsWindowVisible(hwnd)&&hidden&&active,"hidden at first startup");Hot();
   for(int i=0;i<200&&core==null&&active;i++)await Task.Delay(200);
   Assert(core!=null,"webview core");Snap("playing.png");await Task.Delay(7500);
   foreach(var ext in new[]{"webm","mp4"}){
      var data=(await core.ExecuteScriptAsync("window['sample"+ext+"']")).Trim('"');
      Console.WriteLine(ext+" "+data.Length+" "+data.Substring(0,Math.Min(45,data.Length)));
      if(data.Length>50)File.WriteAllBytes("fixtures/test."+ext,Convert.FromBase64String(data.Split(',')[1]));
   }
   Console.WriteLine(await core.ExecuteScriptAsync("document.body.innerText.slice(0,120)"));
   Assert(await core.ExecuteScriptAsync("document.querySelector('video').paused")=="false","playing before hide");
   Hot();await Task.Delay(600);
   Assert(core.IsMuted&&!IsWindowVisible(hwnd),"muted and hidden");
   Assert(await core.ExecuteScriptAsync("document.querySelector('video').paused")=="true","pause on hide");
   Hot();await Task.Delay(650);
   Assert(!core.IsMuted&&IsWindowVisible(hwnd),"restored unmuted");
   Assert(await core.ExecuteScriptAsync("document.querySelector('video').paused")=="false","auto resume");
   await core.ExecuteScriptAsync("document.querySelector('video').pause()");Hot();await Task.Delay(200);Hot();await Task.Delay(400);
   Assert(await core.ExecuteScriptAsync("document.querySelector('video').paused")=="true","manual pause retained");
   await core.ExecuteScriptAsync("document.querySelector('video').play()");auto=false;Hot();await Task.Delay(400);Hot();await Task.Delay(400);
   Assert(await core.ExecuteScriptAsync("document.querySelector('video').paused")=="true","optional resume disabled");
   auto=true;
   foreach(var ext in new[]{"webm","mp4"}){
      if(!File.Exists("fixtures/test."+ext)){Console.WriteLine("No sample "+ext);continue;}
      Open("https://player.test/test."+ext);
      for(int i=0;i<60;i++){await Task.Delay(180);if(await core.ExecuteScriptAsync("document.querySelector('video')?.currentTime>0&&location.pathname.endsWith('"+ext+"')")=="true")break;}
      Console.WriteLine(await core.ExecuteScriptAsync("document.querySelector('video')?.currentTime"));
      Assert(await core.ExecuteScriptAsync("document.querySelector('video')?.paused")=="false","direct play "+ext);
      Assert(Get<Border>("Notice").Visibility!=Visibility.Visible,"no false error");
      Hot();await Task.Delay(400);Assert(await core.ExecuteScriptAsync("document.querySelector('video')?.paused")=="true","direct pause "+ext);
      Hot();await Task.Delay(300);Assert(await core.ExecuteScriptAsync("document.querySelector('video')?.paused")=="false","direct resume "+ext);
   }
   Home();await Task.Delay(450);Assert(core.IsMuted&&core.Source=="about:blank","home and release");
   Open("https://player.test/test.mp4");
   Hot();
   await Task.Delay(600);Assert(hidden&&!IsWindowVisible(hwnd)&&active,"hidden during startup");Hot();
   for(int i=0;i<60&&core==null&&active;i++)await Task.Delay(160);
   Assert(core!=null,"reopen browser");await Task.Delay(800);
   Assert(!core.IsMuted&&IsWindowVisible(hwnd),"restore after startup");
   for(int i=0;i<45;i++){if(await core.ExecuteScriptAsync("document.querySelector('video')?.currentTime>0")=="true")break;await Task.Delay(180);}
   Assert(await core.ExecuteScriptAsync("document.querySelector('video')?.currentTime>0")=="true","video advances after reopening");
   Edit();Candidate(0,119);EndEdit();
   Home();
 }
}
