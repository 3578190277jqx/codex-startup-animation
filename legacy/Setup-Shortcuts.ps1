$ErrorActionPreference = 'Stop'
$launcherFile = Join-Path $PSScriptRoot 'CodexStartup.exe'
if (-not (Test-Path -LiteralPath $launcherFile -PathType Leaf)) { throw 'CodexStartup.exe is missing. Keep this script beside the launcher.' }
$shortcutShell = New-Object -ComObject WScript.Shell
$desktopFolder = [Environment]::GetFolderPath('Desktop')
$links = @(
    @{Name='Codex 动画启动'; Args=''; Description='播放自选启动动画，然后打开 Codex'},
    @{Name='Codex 动画设置'; Args='--settings'; Description='更换动画、导入 Steam 壁纸、调整时长'}
)
foreach ($item in $links) {
    foreach ($folder in @($PSScriptRoot, $desktopFolder)) {
        $shortcutFile = Join-Path $folder ($item.Name + '.lnk')
        if (Test-Path -LiteralPath $shortcutFile) {
            $existing = $shortcutShell.CreateShortcut($shortcutFile)
            if ($existing.TargetPath -and $existing.TargetPath -ne $launcherFile) {
                Copy-Item -LiteralPath $shortcutFile -Destination ($shortcutFile + '.backup-' + (Get-Date -Format 'yyyyMMddHHmmss'))
            }
        }
        $shortcut = $shortcutShell.CreateShortcut($shortcutFile)
        $shortcut.TargetPath = $launcherFile
        $shortcut.Arguments = $item.Args
        $shortcut.WorkingDirectory = $PSScriptRoot
        $shortcut.Description = $item.Description
        $shortcut.WindowStyle = 1
        $shortcut.IconLocation = $launcherFile + ',0'
        $shortcut.Save()
        Write-Output $shortcutFile
    }
}
[Runtime.InteropServices.Marshal]::FinalReleaseComObject($shortcutShell) | Out-Null
