param([switch]$Native,[switch]$Flow,[switch]$Impact,[switch]$Author,[switch]$Preset)
$ErrorActionPreference='Stop'
$folder=Split-Path -Parent $PSScriptRoot
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$testName=if($Author){'AuthorGeometryTests'}elseif($Impact){'ImpactTests'}elseif($Flow){'RevealFlowTests'}elseif($Native){'RevealNativeTests'}else{'RevealTests'}
$testExe=Join-Path $folder ($testName+'.exe')
try {
 $runtime=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\WPF'
 $wpf=@('WindowsBase.dll','PresentationCore.dll','PresentationFramework.dll','UIAutomationClient.dll','UIAutomationTypes.dll'|ForEach-Object{'/r:'+(Join-Path $runtime $_)})
 & $compiler /nologo /utf8output /platform:x64 /r:System.Xaml.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll @wpf ('/r:'+(Join-Path $folder 'CodexInPlace.exe')) ('/out:'+$testExe) (Join-Path $PSScriptRoot ($testName+'.cs'))
 if($LASTEXITCODE -ne 0){throw 'Reveal test compilation failed'}
 if($Preset){& $testExe --impact-preset}else{& $testExe}
 if($LASTEXITCODE -ne 0){throw 'Reveal tests failed'}
} finally {if(Test-Path -LiteralPath $testExe){Remove-Item -LiteralPath $testExe}}
