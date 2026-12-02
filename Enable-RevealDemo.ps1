param([switch]$Restore)
$ErrorActionPreference='Stop'
$data=Join-Path $env:LOCALAPPDATA 'CodexStartup'
$settingsPath=Join-Path $data 'settings.json'
$backupPath=Join-Path $data 'settings.before-screen-reveal.json'
$null=New-Item -ItemType Directory -Force -Path $data
if($Restore){
 if(!(Test-Path -LiteralPath $backupPath)){throw 'No screen-reveal backup exists.'}
 $json=[IO.File]::ReadAllText($backupPath)
 $null=$json | ConvertFrom-Json
}else{
 if(!(Test-Path -LiteralPath $settingsPath)){throw 'Open CodexSettings.exe and save settings first.'}
 if(!(Test-Path -LiteralPath $backupPath)){Copy-Item -LiteralPath $settingsPath -Destination $backupPath}
 $config=Get-Content -LiteralPath $settingsPath -Raw | ConvertFrom-Json
 $asset=Join-Path $PSScriptRoot 'anim\out\startup.webm'
 if(!(Test-Path -LiteralPath $asset)){throw 'The bundled reveal video is missing.'}
 $manifest=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'anim\out\manifest.json') -Raw | ConvertFrom-Json
 $config | Add-Member -NotePropertyName AssetPath -NotePropertyValue $asset -Force
 foreach($entry in $manifest.PSObject.Properties){
   if($entry.Name.StartsWith('Reveal') -or $entry.Name -eq 'ScreenKeyframes'){
     $config | Add-Member -NotePropertyName $entry.Name -NotePropertyValue $entry.Value -Force
   }
 }
 $paths=@($config.ImportedPaths | Where-Object {$_})
 if($paths -notcontains $asset){$paths+= $asset}
 $config | Add-Member -NotePropertyName ImportedPaths -NotePropertyValue $paths -Force
 $json=$config | ConvertTo-Json -Depth 12
}
$temp=$settingsPath+'.'+[Guid]::NewGuid().ToString('N')+'.tmp'
try{
 [IO.File]::WriteAllText($temp,$json,(New-Object Text.UTF8Encoding($false)))
 if(Test-Path -LiteralPath $settingsPath){[IO.File]::Replace($temp,$settingsPath,[NullString]::Value)}else{[IO.File]::Move($temp,$settingsPath)}
}finally{if(Test-Path -LiteralPath $temp){Remove-Item -LiteralPath $temp}}
Write-Output $(if($Restore){'Previous settings restored.'}else{'Screen reveal demo enabled. Previous settings backed up: '+$backupPath})
Write-Output 'No desktop shortcuts were changed.'
