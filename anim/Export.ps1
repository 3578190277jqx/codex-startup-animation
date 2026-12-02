param([string]$OutputDirectory=(Join-Path $PSScriptRoot 'out'))
$ErrorActionPreference='Stop'
$folder=Split-Path -Parent $PSScriptRoot
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$exe=Join-Path $folder 'CodexAuthorExport.exe'
try{
 & $compiler /nologo /platform:x64 /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll ('/r:'+(Join-Path $folder 'Microsoft.Web.WebView2.Core.dll')) ('/r:'+(Join-Path $folder 'Microsoft.Web.WebView2.WinForms.dll')) ('/out:'+$exe) (Join-Path $PSScriptRoot 'Export.cs')
 if($LASTEXITCODE -ne 0){throw 'Author export build failed'}
 & $exe $PSScriptRoot $OutputDirectory
 if($LASTEXITCODE -ne 0){throw 'Author export failed'}
}finally{if(Test-Path -LiteralPath $exe){Remove-Item -LiteralPath $exe}}
