$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$output = Join-Path (Split-Path -Parent $PSScriptRoot) 'CodexStartup.exe'
$sourceFiles = @(Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs' | ForEach-Object FullName)
$refs = @('System.dll','System.Core.dll','System.Drawing.dll','System.Windows.Forms.dll','System.Web.Extensions.dll','System.Xaml.dll')
$referenceArgs = @($refs | ForEach-Object { '/r:' + (Join-Path $framework $_) })
$referenceArgs += @('WindowsBase.dll','PresentationCore.dll','PresentationFramework.dll' | ForEach-Object { '/r:' + (Join-Path (Join-Path $framework 'WPF') $_) })
& (Join-Path $framework 'csc.exe') /nologo /target:winexe /platform:x64 /optimize+ /utf8output ('/win32icon:' + (Join-Path $PSScriptRoot 'CodexStartup.ico')) ('/win32manifest:' + (Join-Path $PSScriptRoot 'app.manifest')) ('/out:' + $output) @referenceArgs @sourceFiles
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
Write-Output $output
