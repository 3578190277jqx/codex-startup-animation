param([string[]]$Asset=@('--builtin'),[switch]$Preview)
$ErrorActionPreference='Stop'
$runtime=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$folder=Split-Path -Parent $PSScriptRoot
$temporary=Join-Path ([IO.Path]::GetTempPath()) ('CodexStartup-integration-'+[Guid]::NewGuid().ToString('N'))
$null=New-Item -ItemType Directory -Path $temporary
$test=if($Preview){'PreviewHarness'}else{'TestNativeStartup'}
$executable=Join-Path $temporary ($test+'.exe')
$previous=$env:CODEX_INPLACE_TEST_FOLDER
try{
 $references=@('System.Drawing.dll','System.Windows.Forms.dll','System.Xaml.dll')
 if($Preview){$references+=@('WindowsBase.dll','PresentationCore.dll','PresentationFramework.dll'|ForEach-Object{Join-Path (Join-Path $runtime 'WPF') $_})}
 $refArgs=@($references|ForEach-Object{'/r:'+$_})
 & (Join-Path $runtime 'csc.exe') /nologo /utf8output ('/out:'+$executable) @refArgs (Join-Path $PSScriptRoot ($test+'.cs'))
 if($LASTEXITCODE -ne 0){throw 'Integration test compilation failed.'}
 $env:CODEX_INPLACE_TEST_FOLDER=$folder
 & $executable @Asset
 if($LASTEXITCODE -ne 0){throw 'Integration test failed.'}
}finally{
 $env:CODEX_INPLACE_TEST_FOLDER=$previous
 if(Test-Path -LiteralPath $executable){Remove-Item -LiteralPath $executable}
 Remove-Item -LiteralPath $temporary
}
