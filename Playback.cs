using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
partial class Player {
 WebView2 web;
 CoreWebView2 core;
 readonly List<CoreWebView2Frame> frames=new List<CoreWebView2Frame>();
 string nextUrl;
 bool loaderReady;
 bool goingBack;
 TaskCompletionSource<bool> waitForWindow;
 void ReleaseWait(){
    var pending=waitForWindow;waitForWindow=null;
    if(pending!=null)pending.TrySetResult(true);
 }
 static bool Http(string s){ Uri u;return Uri.TryCreate(s,UriKind.Absolute,out u)&&(u.Scheme=="http"||u.Scheme=="https")&&!string.IsNullOrEmpty(u.Host)&&u.UserInfo.Length==0; }
 static string Extract(string input){
  string s=input.Trim();
  var match=Regex.Match(s,@"https?://[^\s<>""“”【】。，！、]+",RegexOptions.IgnoreCase);
  if(match.Success)s=match.Value;
  else if(Regex.IsMatch(s,@"^[^\s/:]+\.[^\s/:]+(:\d+)?([/?#]|$)"))s="https://"+s;
  s=s.TrimEnd('。','，','；','！','）','】','、');
  Uri u;
  return Http(s)&&Uri.TryCreate(s,UriKind.Absolute,out u)?u.AbsoluteUri:null;
 }
 void Layout(){
  bool small=win.ActualWidth<690;
  Visible("BrowserBar",active);Visible("Brand",!active); Visible("Keys",active);Visible("HideLabel",!active);
  Visible("Reload",!small);
  Get<Grid>("BrowserBar").Margin=new Thickness(46,0,small?240:298,0);
  Get<Grid>("Top").Height=active?48:52;
 }
 void Home(){
  if(editing)EndEdit();
  if(full)Fullscreen(false);
  active=false;goingBack=false;
  if(core==null)Stop();
  else{
    try{core.IsMuted=true;core.Stop();core.Navigate("about:blank");}catch{Stop();}
  }
  Layout();Visible("WebHost",false);Visible("Landing",true);
  Alert("");url.Focus();url.SelectAll();
 }
 void Stop(){
  var b=web;web=null;core=null;frames.Clear();
  ReleaseWait();
  if(b!=null){Get<Grid>("WebHost").Children.Remove(b);b.Dispose();}
 }
 void Fullscreen(bool enter){
  if(enter==full)return;
  full=enter;Visible("Top",!enter);
  if(enter){previous=win.WindowState;win.WindowState=WindowState.Maximized;}
  else win.WindowState=previous;
 }
 // Each frame remembers only the media that was playing before the window was hidden.
 const string Hook=@"(()=>{
 if(window.__fuguangVisibility)return;
 let asleep=false, targets=new Set();
 function pause(el){
   if(!el.paused && !el.ended){targets.add(el);el.pause()}
 }
 document.addEventListener('play',e=>{if(asleep&&e.target instanceof HTMLMediaElement)pause(e.target)},true);
 window.__fuguangVisibility=(hide,resume)=>{
   asleep=hide;
   if(hide){
     document.querySelectorAll('video,audio').forEach(pause);
     if(document.pictureInPictureElement)document.exitPictureInPicture().catch(()=>{});
   }else{
     let list=[...targets];targets.clear();
     if(resume)list.forEach(el=>{if(el.isConnected&&el.paused&&!el.ended)el.play().catch(()=>{})});
   }
 };
 })();";
 string Script(bool hide)=>Hook+"window.__fuguangVisibility("+(hide?"true":"false")+","+(auto?"true":"false")+");";
 async void RunFrame(CoreWebView2Frame f,string script){try{await f.ExecuteScriptAsync(script);}catch{}}
 async void RunPage(CoreWebView2 c,string script){try{await c.ExecuteScriptAsync(script);}catch{}}
 void Media(bool hide){
   if(core==null)return;
   var s=Script(hide);RunPage(core,s);
   foreach(var f in frames.ToArray())RunFrame(f,s);
 }
 void FrameAdded(object o,CoreWebView2FrameCreatedEventArgs args){
   var f=args.Frame;frames.Add(f);f.Destroyed+=(s,e)=>frames.Remove(f);
   f.FrameCreated+=FrameAdded;
   f.DOMContentLoaded+=(s,e)=>{if(hidden)RunFrame(f,Script(true));};
 }
 async void Open(string raw){
   var link=Extract(raw);
   if(link==null){Alert("没找到可用的网址，请粘贴以 https:// 或 http:// 开头的视频链接。");return;}
   if(editing)EndEdit();
   Alert("");active=true;Layout();Visible("Landing",false);Visible("WebHost",true);
   address.Text=nextUrl=link;
   if(web!=null){if(core!=null){core.IsMuted=hidden;core.Navigate(link);web.Focus();}return;}
   var b=new WebView2();
   web=b;
   try{
     if(!loaderReady){
       CoreWebView2Environment.SetLoaderDllFolderPath(Start.LoaderPath);
       loaderReady=true;
     }
     b.DefaultBackgroundColor=System.Drawing.Color.FromArgb(8,12,19);
     var options=new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required --disable-features=HardwareMediaKeyHandling,GlobalMediaControls,PictureInPicture");
     var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(Start.Data,"Web"),options);
     while(b==web&&hidden){
       waitForWindow=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
       await waitForWindow.Task;
     }
     if(b!=web)return;
     Get<Grid>("WebHost").Children.Add(b);
     b.UpdateLayout();
     await b.EnsureCoreWebView2Async(env);
     if(b!=web)return;
     var c=b.CoreWebView2;
     c.IsMuted=hidden;
     c.Settings.AreHostObjectsAllowed=false;
     c.Settings.IsWebMessageEnabled=false;
     c.Settings.IsStatusBarEnabled=false;
     c.Settings.IsPasswordAutosaveEnabled=false;
     c.Settings.IsGeneralAutofillEnabled=false;
     c.Settings.AreDefaultScriptDialogsEnabled=false;
     c.Settings.AreDevToolsEnabled=false;
     c.Settings.AreDefaultContextMenusEnabled=false;
     c.Settings.AreBrowserAcceleratorKeysEnabled=false;
     c.PermissionRequested+=(s,e)=>e.State=CoreWebView2PermissionState.Deny;
     c.LaunchingExternalUriScheme+=(s,e)=>e.Cancel=true;
     c.NewWindowRequested+=(s,e)=>{e.Handled=true;if(e.IsUserInitiated&&Http(e.Uri)&&!hidden&&c==core)c.Navigate(e.Uri);};
     c.DownloadStarting+=(s,e)=>{e.Cancel=true;e.Handled=true;if(c==core)Alert("该链接要求下载文件，请使用可直接在浏览器中播放的视频地址。");};
     c.ContainsFullScreenElementChanged+=(s,e)=>{if(core==c&&active)Fullscreen(c.ContainsFullScreenElement);};
     c.NavigationStarting+=(s,e)=>{
        if(!Http(e.Uri)&&e.Uri!="about:blank"){e.Cancel=true;return;}
        if(c==core&&active&&Http(e.Uri)){Alert("");address.Text=e.Uri;}
     };
     c.SourceChanged+=(s,e)=>{
       if(c!=core||!active)return;
       if(Http(c.Source))address.Text=c.Source;
       else if(goingBack&&c.Source=="about:blank")win.Dispatcher.BeginInvoke(new Action(Home));
       goingBack=false;
     };
     c.NavigationCompleted+=(s,e)=>{
       if(c!=core||!active)return;
       // Chromium can hand off a top-level response to its media player and abort the navigation.
       if(!e.IsSuccess&&e.WebErrorStatus!=CoreWebView2WebErrorStatus.OperationCanceled&&e.WebErrorStatus!=CoreWebView2WebErrorStatus.ConnectionAborted)
          Alert("网址打开失败，请检查网络或链接。可点击刷新重试。");
       if(hidden)Media(true);
     };
     c.ProcessFailed+=(s,e)=>{if(c==core&&(e.ProcessFailedKind==CoreWebView2ProcessFailedKind.BrowserProcessExited||e.ProcessFailedKind==CoreWebView2ProcessFailedKind.RenderProcessExited)){
        win.Dispatcher.BeginInvoke(new Action(()=>{if(core==c){Stop();Home();Alert("网页进程已退出，请重新打开视频。");}}));
     }};
     c.FrameCreated+=FrameAdded;
     c.DOMContentLoaded+=(s,e)=>{if(c==core&&hidden)RunPage(c,Script(true));};
#if TEST
     c.SetVirtualHostNameToFolderMapping("player.test",Path.GetFullPath("fixtures"),CoreWebView2HostResourceAccessKind.Allow);
     c.NavigationCompleted+=(s,e)=>Console.WriteLine("loaded "+e.IsSuccess+" "+e.WebErrorStatus+" "+c.Source);
     c.ProcessFailed+=(s,e)=>Console.WriteLine(e.ProcessFailedKind+" "+e.Reason+" "+e.ExitCode);
#endif
     if(b!=web)return;
     core=c;c.IsMuted=hidden;c.Navigate(nextUrl);if(!hidden)b.Focus();
   }catch(Exception ex){if(b==web){
#if TEST
     Console.WriteLine(ex);
#endif
     Home();Alert("无法启动内置浏览器，请检查 Microsoft Edge WebView2 运行时。\n"+ex.GetBaseException().Message);
   }}
 }
}
