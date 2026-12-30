param([switch]$Test)
$ErrorActionPreference="Stop"
Set-Location -LiteralPath $PSScriptRoot
$wpf="C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"
$compiler="C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\Roslyn\csc.exe"
if (!(Test-Path $compiler)) { $compiler=(Get-Command csc.exe).Source }
$items=@('/nologo','/optimize+','/platform:x64','/codepage:65001','/win32icon:light.ico','/win32manifest:app.manifest','/r:Microsoft.Web.WebView2.Core.dll','/r:Microsoft.Web.WebView2.Wpf.dll','/r:System.Xaml.dll','/r:System.Drawing.dll',"/r:$wpf\WindowsBase.dll","/r:$wpf\PresentationCore.dll","/r:$wpf\PresentationFramework.dll",'Fuguang.cs','Playback.cs')
foreach($f in 'Main.xaml','light.ico','dusk.jpg','Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.Wpf.dll','WebView2Loader.dll'){$items+="/resource:$f,$f"}
if($Test){$items+='/define:TEST','Checks.cs','/out:Check.exe','/target:exe'}else{$items+='/out:Fuguang.exe','/target:winexe'}
& $compiler @items
exit $LASTEXITCODE
