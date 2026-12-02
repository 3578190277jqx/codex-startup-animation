param([switch]$Restore)
$ErrorActionPreference='Stop'
$data=Join-Path $env:LOCALAPPDATA 'CodexStartup'
$path=Join-Path $data 'settings.json'
$backup=Join-Path $data 'settings.before-dragon.json'
if($Restore){
 if(!(Test-Path -LiteralPath $backup)){throw 'Dragon settings backup does not exist'}
 $text=[IO.File]::ReadAllText($backup)
 $null=$text|ConvertFrom-Json
}else{
 $asset=Join-Path $PSScriptRoot 'dragon\startup.mp4'
 if(!(Test-Path -LiteralPath $asset)){throw 'Bundled Dragon video is missing'}
 if(!(Test-Path -LiteralPath $backup)){Copy-Item -LiteralPath $path -Destination $backup}
 $settings=Get-Content -LiteralPath $path -Raw|ConvertFrom-Json
 $settings|Add-Member -NotePropertyName AssetPath -NotePropertyValue $asset -Force
 $settings|Add-Member -NotePropertyName StartupRenderer -NotePropertyValue 'dragon' -Force
 $settings.DurationSeconds=14
 $paths=@($settings.ImportedPaths|Where-Object{$_})
 if($paths -notcontains $asset){$paths+=$asset}
 $settings.ImportedPaths=$paths
 $text=$settings|ConvertTo-Json -Depth 12
}
$temporary=$path+'.'+[Guid]::NewGuid().ToString('N')+'.tmp'
try{[IO.File]::WriteAllText($temporary,$text,(New-Object Text.UTF8Encoding($false)));[IO.File]::Replace($temporary,$path,[NullString]::Value)}
finally{if(Test-Path -LiteralPath $temporary){Remove-Item -LiteralPath $temporary}}
Write-Output $(if($Restore){'Pre-Dragon settings restored.'}else{'Dragon reference animation enabled; existing library and mute preference preserved.'})
Write-Output 'No desktop shortcuts or original Codex resources were changed.'
