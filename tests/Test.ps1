$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$sourceRoot = Join-Path (Split-Path -Parent $PSScriptRoot) 'source'
$testFolder = Join-Path ([IO.Path]::GetTempPath()) ('CodexStartup-tests-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $testFolder | Out-Null
foreach ($test in @(
    @{Name='WallpaperLibraryTests'; Source='WallpaperLibrary.cs'},
    @{Name='EngineCommandsTests'; Source='EngineCommands.cs'},
    @{Name='StartupInputTests'; Source='StartupInputGate.cs'},
    @{Name='WindowWatcherTests'; Source='OriginalWindowWatcher.cs'}
)) {
    $testExe = Join-Path $testFolder ($test.Name + '.exe')
    & $compiler /nologo /utf8output /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll ('/out:' + $testExe) (Join-Path $PSScriptRoot ($test.Name + '.cs')) (Join-Path $sourceRoot $test.Source)
    if ($LASTEXITCODE -ne 0) { throw ('Compilation failed: ' + $test.Name) }
    & $testExe
    if ($LASTEXITCODE -ne 0) { throw ('Test failed: ' + $test.Name) }
    Remove-Item -LiteralPath $testExe
}
Remove-Item -LiteralPath $testFolder
