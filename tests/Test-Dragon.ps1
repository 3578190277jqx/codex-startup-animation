param([switch]$Runtime,[switch]$Placement,[switch]$Fast,[switch]$NativePlacement)
$ErrorActionPreference='Stop'
$folder=Split-Path -Parent $PSScriptRoot
$runtimeRoot=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler=Join-Path $runtimeRoot 'csc.exe'
$references=@('System.dll','System.Core.dll','System.Xaml.dll','System.Drawing.dll','System.Windows.Forms.dll','System.Web.Extensions.dll')
$references+=@('WindowsBase.dll','PresentationCore.dll','PresentationFramework.dll','UIAutomationClient.dll','UIAutomationTypes.dll'|ForEach-Object{Join-Path $runtimeRoot ('WPF\'+$_)})
$refArgs=@($references|ForEach-Object{'/r:'+$_})
$name=if($Runtime){'DragonRuntimeTests'}elseif($NativePlacement){'DragonNativePlacementTests'}elseif($Placement){'DragonPlacementTests'}else{'DragonBridgeTests'}
$testExe=Join-Path $folder ($name+'.exe')
try{
 if($Runtime -or $NativePlacement){
  & $compiler /nologo /platform:x64 ('/win32manifest:'+(Join-Path $folder 'source\app.manifest')) ('/main:'+$name) @refArgs ('/out:'+$testExe) (Join-Path $PSScriptRoot ($name+'.cs')) (Join-Path $folder 'source\dragon\Upstream.cs') (Join-Path $folder 'source\dragon\SessionEntry.cs')
 }elseif($Placement){& $compiler /nologo /platform:x64 @refArgs ('/r:'+(Join-Path $folder 'CodexDragonRenderer.exe')) ('/out:'+$testExe) (Join-Path $PSScriptRoot 'DragonPlacementTests.cs')}
 else{& $compiler /nologo /platform:x64 ('/r:'+(Join-Path $folder 'CodexInPlace.exe')) ('/out:'+$testExe) (Join-Path $PSScriptRoot 'DragonBridgeTests.cs')}
 if($LASTEXITCODE -ne 0){throw 'Dragon test build failed'}
 if($Runtime){
  foreach($mode in @('complete','escape','wait','bad-media')){
   $report=Join-Path ([IO.Path]::GetTempPath()) ('codex-dragon-test-'+$mode+'-'+[Guid]::NewGuid().ToString('N'))
   if($Fast){& $testExe $mode $report --fast}else{& $testExe $mode $report}
   if($LASTEXITCODE -ne 0){throw ('Dragon runtime failed: '+$mode)}
  }
 }else{& $testExe;if($LASTEXITCODE -ne 0){throw 'Bridge tests failed'}}
}finally{if(Test-Path -LiteralPath $testExe){Remove-Item -LiteralPath $testExe}}
