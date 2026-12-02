$ErrorActionPreference='Stop'
$runtime=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler=Join-Path $runtime 'csc.exe'
$output=Split-Path -Parent $PSScriptRoot
function Compile-Source([string]$name,[string[]]$sources,[string[]]$references,[string]$kind='exe'){
 $sourceArgs=@($sources | ForEach-Object {Join-Path $PSScriptRoot $_})
 $refArgs=@($references | ForEach-Object {'/r:'+$_})
 & $compiler /nologo /utf8output /platform:x64 ('/win32manifest:'+(Join-Path $PSScriptRoot 'app.manifest')) ('/target:'+$kind) ('/out:'+(Join-Path $output $name)) @refArgs @sourceArgs
 if($LASTEXITCODE -ne 0){throw ('Build failed: '+$name)}
}
$automation=@('System.Web.Extensions.dll')+@('UIAutomationClient.dll','UIAutomationTypes.dll','WindowsBase.dll' | ForEach-Object {Join-Path (Join-Path $runtime 'WPF') $_})
Compile-Source 'CodexBridge.exe' @('Bridge.cs') $automation
$integration=@('StartupInputGate.cs','OriginalWindowWatcher.cs','OriginalIntegration.cs','StartupLog.cs','DragonStartup.cs')
Compile-Source 'CodexInPlace.exe' (@('Launcher.cs','WallpaperLibrary.cs','DwmRevealHost.cs')+$integration) @('System.Drawing.dll','System.Windows.Forms.dll','System.Web.Extensions.dll','Microsoft.CSharp.dll','System.Core.dll') 'winexe'
$media=@('System.Drawing.dll','System.Windows.Forms.dll','System.Web.Extensions.dll')+@('Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll'|ForEach-Object{Join-Path $output $_})
Compile-Source 'CodexEmbeddedHost.exe' @('EmbeddedEngineHost.cs','EmbeddedSurface.cs','VideoSurface.cs','StartupLog.cs','StartupArtwork.cs','EngineCommands.cs','WallpaperLibrary.cs') $media
$wpf=@('System.Xaml.dll','System.Drawing.dll','System.Windows.Forms.dll','System.Web.Extensions.dll','Microsoft.CSharp.dll','System.Core.dll')
$wpf+=@('WindowsBase.dll','PresentationCore.dll','PresentationFramework.dll' | ForEach-Object {Join-Path (Join-Path $runtime 'WPF') $_})
Compile-Source 'CodexSettings.exe' (@('SettingsProgram.cs','SettingsWindow.cs','NativePreviewWindow.cs','DwmRevealHost.cs','StartupArtwork.cs','EngineCommands.cs','WallpaperLibrary.cs')+$integration) $wpf 'winexe'
& $compiler /nologo /utf8output /platform:x64 /target:winexe /main:CodexDragonEntry ('/win32manifest:'+(Join-Path $PSScriptRoot 'app.manifest')) ('/out:'+(Join-Path $output 'CodexDragonRenderer.exe')) @($wpf|ForEach-Object{'/r:'+$_}) (Join-Path $PSScriptRoot 'dragon\Upstream.cs') (Join-Path $PSScriptRoot 'dragon\SessionEntry.cs')
if($LASTEXITCODE -ne 0){throw 'Dragon renderer build failed'}
Compile-Source 'CodexDragonPreview.exe' @('dragon\PreviewSource.cs') @('System.Drawing.dll','System.Windows.Forms.dll')
Write-Output 'Built all six executables.'
