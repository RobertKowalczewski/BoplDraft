param([string]$GameDir,[switch]$Restore)
$ErrorActionPreference='Stop'
if(-not $GameDir){Write-Host 'Steam > Bopl Battle > Properties > Installed Files > Browse';$GameDir=(Read-Host 'Game folder').Trim().Trim('"')}
$GameDir=(Resolve-Path -LiteralPath $GameDir).Path
if(Get-Process -Name BoplBattle -ErrorAction SilentlyContinue){throw 'Close Bopl Battle first.'}
$cfg=Join-Path $GameDir 'BepInEx\config\BepInEx.cfg'
$backup=$cfg+'.bopldraft-startup.bak'
if(-not(Test-Path -LiteralPath $cfg -PathType Leaf)){throw "Missing: $cfg"}
if($Restore){
 if(-not(Test-Path -LiteralPath $backup -PathType Leaf)){throw "No startup backup: $backup"}
 Write-Host 'Restoring the original BepInEx configuration, including other settings saved in that backup.'
 Copy-Item -LiteralPath $backup -Destination $cfg -Force
 Write-Host 'Original configuration restored.';exit 0
}
# Change only the named keys in their exact sections, preserving unrelated configuration.
$lines=[System.IO.File]::ReadAllLines($cfg)
$targets=@{
 'Chainloader/HideManagerGameObject'='true';
 'Preloader.Entrypoint/Assembly'='UnityEngine.CoreModule.dll';
 'Preloader.Entrypoint/Type'='MonoBehaviour';
 'Preloader.Entrypoint/Method'='.cctor';
 'Logging.Disk/WriteUnityLog'='true'
}
$seen=@{};$section=''
for($i=0;$i -lt $lines.Length;$i++){
 if($lines[$i] -match '^\s*\[([^\]]+)\]\s*$'){$section=$Matches[1];continue}
 if($lines[$i] -match '^\s*([A-Za-z][A-Za-z0-9]*)\s*=\s*(.*?)\s*$'){
  $key=$Matches[1];$old=$Matches[2];$full=$section+'/'+$key
  if($targets.ContainsKey($full)){
   if($seen.ContainsKey($full)){throw "Duplicate configuration key: $full. No file changed."}
   $seen[$full]=$true;$lines[$i]=$key+' = '+$targets[$full]
   Write-Host "$full : $old -> $($targets[$full])"
  }
 }
}
foreach($full in $targets.Keys){if(-not $seen.ContainsKey($full)){throw "Missing configuration key: $full. No file changed."}}
if(-not(Test-Path -LiteralPath $backup)){Copy-Item -LiteralPath $cfg -Destination $backup;Write-Host "Backup: $backup"}else{Write-Host "Keeping existing backup: $backup"}
# Write a temporary file before replacing the config; no managed assemblies are changed.
$temp=$cfg+'.bopldraft.tmp'
[System.IO.File]::WriteAllLines($temp,$lines,(New-Object System.Text.UTF8Encoding($false)))
Move-Item -LiteralPath $temp -Destination $cfg -Force
Write-Host 'Startup settings updated. Launch Bopl Battle and test the main menu, F8 and a local match.'
Write-Host 'If the game no longer starts, run RestoreStartup.bat to undo these settings.'
