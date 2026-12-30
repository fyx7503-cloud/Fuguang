# 浮光 · Windows 在线播放器

[下载 Fuguang.exe（Windows x64）](https://github.com/fyx7503-cloud/Fuguang/releases/latest/download/Fuguang.exe) · [查看版本说明](https://github.com/fyx7503-cloud/Fuguang/releases/latest)

双击 Fuguang.exe，粘贴视频网页、分享文字或能在 Edge 里直接播放的 MP4、WebM 网址，按回车播放。播放时可以在顶部改网址，点击左上角图标会停止视频并返回首页。图钉可切换窗口置顶。

## 快捷键

- 默认按 Ctrl + Alt + H 隐藏，再按一次唤回。最小化时按快捷键会还原窗口。隐藏时没有托盘图标，重新双击程序也能唤回。
- 点击首页左下角的按键，或播放时顶部的键盘图标。按新组合键或单独的 F1 至 F11，例如 F8，然后点保存。系统保留或被占用的键可能无法设置。选择单键后，在其他程序里该键也会触发播放器。
- 隐藏时播放器立即静音，并尝试暂停网页中的标准音视频。首页右下角可以关闭自动续播。播放器用网页的实际播放状态判断是否续播。直播、广告、跨域播放器或使用特殊播放机制的页面可能有不同表现。
- 右上角的关闭按钮会退出程序并释放全局快捷键。最小化按钮会保留任务栏图标。

## 运行环境与隐私

适用于安装了 .NET Framework 4.8 和新版 Microsoft Edge WebView2 Runtime 的 Windows 10 / 11 x64。网页播放受站点的登录、地区、版权、格式和内嵌浏览器支持情况影响。浏览器会阻止文件下载、外部程序跳转和网页的相机、麦克风等权限请求。

%LOCALAPPDATA%\FuguangPlayer 存放快捷键、续播偏好、WebView2 加载组件及浏览器数据。网页可能保留 Cookie、登录状态和缓存。隐藏只影响窗口和声音，进程与网络活动仍可见。没有安装服务或添加开机启动项。

## 编译

解压源码包，在此文件夹用 PowerShell 运行 .\build.ps1 即可生成单文件 Fuguang.exe。脚本使用 Visual Studio 的 Roslyn C# 编译器和系统 .NET Framework WPF 程序集。如使用其他版本的 Visual Studio，可在开发人员 PowerShell 中运行以便找到 csc.exe。附带的 Microsoft.Web.WebView2.Core.dll、Microsoft.Web.WebView2.Wpf.dll 及 x64 WebView2Loader.dll 来自 Microsoft WebView2 SDK 1.0.3967.48。它们会作为资源内嵌，实际运行只需复制生成的 EXE。

Main.xaml 是界面，Fuguang.cs 负责主窗口、设置及热键，Playback.cs 管理网页和播放。dusk.jpg 与 light.ico 为内置美术资源。可选的 art.py 使用 Python、Pillow 和 NumPy 再次生成资源。编译无需运行 Python。

可用 .\build.ps1 -Test 构建 Check.exe。普通测试覆盖快捷键和窗口操作。在当前源码目录将环境变量 FULL 设为 1 后运行 Check.exe，可用 fixtures 中的本地测试页与自制无声片段验证视频播放。测试版使用独立配置目录。运行前请退出正式版以释放默认热键。


## 许可证

浮光的原创代码和资源采用 [GNU Affero General Public License v3.0](LICENSE)（AGPL-3.0）。

随附的 Microsoft WebView2 SDK 组件及其在程序中嵌入的副本适用 [Microsoft 的许可条款](https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.3967.48/License)。


<details>
<summary>Microsoft WebView2 SDK 1.0.3967.48 · 许可全文</summary>

```text
Copyright (C) Microsoft Corporation. All rights reserved.

Redistribution and use in source and binary forms, with or without
modification, are permitted provided that the following conditions are
met:

   * Redistributions of source code must retain the above copyright
notice, this list of conditions and the following disclaimer.
   * Redistributions in binary form must reproduce the above
copyright notice, this list of conditions and the following disclaimer
in the documentation and/or other materials provided with the
distribution.
   * The name of Microsoft Corporation, or the names of its contributors 
may not be used to endorse or promote products derived from this
software without specific prior written permission.

THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS
"AS IS" AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT
LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR
A PARTICULAR PURPOSE ARE DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT
OWNER OR CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL,
SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT
LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE,
DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY
THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT
(INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
```

</details>
