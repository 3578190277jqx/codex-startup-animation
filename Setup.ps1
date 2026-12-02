$ErrorActionPreference='Stop'
$desktop=[Environment]::GetFolderPath('Desktop')
$shell=New-Object -ComObject WScript.Shell
foreach($item in @(@{Name='Codex 原版内嵌启动';Arguments=''},@{Name='Codex 内嵌设置';Arguments='--settings'})){
 $link=$shell.CreateShortcut((Join-Path $desktop ($item.Name+'.lnk')))
 $link.TargetPath=Join-Path $PSScriptRoot 'CodexInPlace.exe'
 $link.Arguments=$item.Arguments
 $link.WorkingDirectory=$PSScriptRoot
 $link.Description='使用已安装的原版 Codex 和原有数据；仅接入启动加载画面'
 $link.WindowStyle=1
 $link.Save()
 Write-Output (Join-Path $desktop ($item.Name+'.lnk'))
}
$oldTarget=Join-Path (Split-Path -Parent $PSScriptRoot) 'Codex-Startup\CodexStartup.exe'
foreach($name in @('Codex 动画启动.lnk','Codex 动画设置.lnk')){
 $oldLink=Join-Path $desktop $name
 if(Test-Path -LiteralPath $oldLink){$link=$shell.CreateShortcut($oldLink);if($link.TargetPath -eq $oldTarget){Remove-Item -LiteralPath $oldLink}}
}
[Runtime.InteropServices.Marshal]::FinalReleaseComObject($shell) | Out-Null
$watcher=Start-Process -FilePath (Join-Path $PSScriptRoot 'CodexInPlace.exe') -ArgumentList '--watch-enable' -WindowStyle Hidden -PassThru
$null=$watcher.WaitForExit(10000)
if(!$watcher.HasExited -or $watcher.ExitCode -ne 0){throw '原入口接入未能启用，请查看 %LOCALAPPDATA%\CodexStartup\player.log。'}
Write-Output '原来的 Codex 入口接入已启用；可在动画设置中取消勾选后应用以关闭。'
