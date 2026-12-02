$ErrorActionPreference='Stop'
$folder=Split-Path -Parent $PSScriptRoot
$pidText=& (Join-Path $folder 'CodexBridge.exe') running
if(!$pidText -or $pidText -eq '0'){throw 'Open the original Codex before refreshing the loading reference viewport.'}
$handleText=& (Join-Path $folder 'CodexBridge.exe') parent $pidText
if(-not ('CodexImpactViewport' -as [type])){
 Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class CodexImpactViewport {
 [StructLayout(LayoutKind.Sequential)]public struct Rect{public int L,T,R,B;}
 [DllImport("user32.dll")]public static extern bool GetClientRect(IntPtr h,out Rect r);
 [DllImport("user32.dll")]public static extern uint GetDpiForWindow(IntPtr h);
 [DllImport("user32.dll")]public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr value);
}
'@
}
$previous=[CodexImpactViewport]::SetThreadDpiAwarenessContext([IntPtr](-4))
try{
 $rect=New-Object CodexImpactViewport+Rect
 $handle=[IntPtr]([long]$handleText)
 if(![CodexImpactViewport]::GetClientRect($handle,[ref]$rect)){throw 'Cannot read original client viewport'}
 $dpi=[CodexImpactViewport]::GetDpiForWindow($handle)
 if($dpi -le 0 -or $rect.R -le 0 -or $rect.B -le 0){throw 'Original viewport is invalid'}
}finally{[CodexImpactViewport]::SetThreadDpiAwarenessContext($previous) | Out-Null}
$path=Join-Path $PSScriptRoot 'loading-reference.js'
$raw=Get-Content -LiteralPath $path -Raw
$reference=$raw.Substring($raw.IndexOf('=')+1).Trim().TrimEnd(';') | ConvertFrom-Json
$reference | Add-Member -NotePropertyName clientCssWidth -NotePropertyValue ($rect.R*96.0/$dpi) -Force
$reference | Add-Member -NotePropertyName clientCssHeight -NotePropertyValue ($rect.B*96.0/$dpi) -Force
$reference | Add-Member -NotePropertyName sourceDpi -NotePropertyValue $dpi -Force
[IO.File]::WriteAllText($path,('globalThis.LoadingReference = '+($reference|ConvertTo-Json -Compress)+';'),(New-Object Text.UTF8Encoding($false)))
Write-Output ('Reference viewport: '+$reference.clientCssWidth+' x '+$reference.clientCssHeight+' CSS px, '+$dpi+' DPI. Read only; original window was not moved.')
