param([string]$GameDir,[switch]$BuildOnly)
$ErrorActionPreference='Stop'
if(-not $GameDir){Write-Host 'Steam > Bopl Battle > Properties > Installed Files > Browse';$GameDir=(Read-Host 'Game folder').Trim().Trim('"')}
$GameDir=(Resolve-Path -LiteralPath $GameDir).Path
$managed=Join-Path $GameDir 'BoplBattle_Data\Managed'
$core=Join-Path $GameDir 'BepInEx\core'
$gameDll=Join-Path $managed 'Assembly-CSharp.dll'
foreach($f in @($gameDll,(Join-Path $core 'BepInEx.dll'),(Join-Path $core '0Harmony.dll'))){if(-not(Test-Path -LiteralPath $f -PathType Leaf)){throw "Missing: $f"}}
$hash=(Get-FileHash -LiteralPath $gameDll -Algorithm SHA256).Hash.ToLowerInvariant()
if($hash -ne '06a154af64ad962e534587058219fb94216c5ce53605bb9af5f77cb433a4ae07'){throw "This preview targets the uploaded March 2025 game assembly. Installed hash: $hash. No files changed."}
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if(-not(Test-Path -LiteralPath $csc)){$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'}
if(-not(Test-Path -LiteralPath $csc)){throw 'Windows .NET Framework C# compiler not found.'}
$src=Join-Path $PSScriptRoot 'src'
$out=Join-Path $PSScriptRoot 'build'
New-Item -ItemType Directory -Force -Path $out | Out-Null
$tests=Join-Path $out 'DraftCoreTests.exe'
$dll=Join-Path $out 'BoplDraft.dll'
$log=Join-Path $out 'BuildReport.txt'
Set-Content -LiteralPath $log -Value "Bopl Draft 0.4.0`nAssembly SHA256: $hash`nCompiler: $csc"
foreach($p in @($tests,$dll)){if(Test-Path -LiteralPath $p){Remove-Item -LiteralPath $p -Force}}
Write-Host 'Compiling pure C# draft logic tests...'
$testArgs=@('/nologo','/langversion:5','/target:exe',('/out:'+$tests),(Join-Path $src 'PerkCatalog.cs'),(Join-Path $src 'DraftConfig.cs'),(Join-Path $src 'DraftCore.cs'),(Join-Path $PSScriptRoot 'tests\CoreTests.cs'))
& $csc @testArgs 2>&1 | Tee-Object -FilePath $log -Append
if($LASTEXITCODE -ne 0 -or -not(Test-Path -LiteralPath $tests)){throw "Core test compilation failed. Send $log"}
Write-Host 'Running draft logic tests...'
& $tests 2>&1 | Tee-Object -FilePath $log -Append
if($LASTEXITCODE -ne 0){throw "Draft tests failed. No mod installed. Send $log"}
Write-Host 'Compiling Bopl Draft against the actual game...'
$refs=@('mscorlib.dll','System.dll','System.Core.dll','netstandard.dll','Assembly-CSharp.dll','UnityEngine.dll','UnityEngine.CoreModule.dll','UnityEngine.IMGUIModule.dll','UnityEngine.InputLegacyModule.dll','UnityEngine.TextRenderingModule.dll','UnityEngine.UIModule.dll','UnityEngine.UI.dll','UnityEngine.ParticleSystemModule.dll','UnityEngine.Physics2DModule.dll','Unity.InputSystem.dll','Unity.TextMeshPro.dll','Facepunch.Steamworks.Win64.dll')|ForEach-Object{Join-Path $managed $_}
$refs+=@((Join-Path $core 'BepInEx.dll'),(Join-Path $core '0Harmony.dll'))
$compilerArgs=@('/nologo','/noconfig','/nostdlib+','/target:library','/optimize+','/langversion:5',('/out:'+$dll))
foreach($r in $refs){if(-not(Test-Path -LiteralPath $r)){throw "Missing compiler reference: $r"};$compilerArgs+=('/reference:'+$r)}
$srcFiles=@('PerkCatalog.cs','DraftConfig.cs','DraftCore.cs','DraftNet.cs','DraftUI.cs','PerkRuntime.cs','GeneralPerks.cs','NegativePerks.cs','WeaponPerks_Mobility.cs','WeaponPerks_Projectiles.cs','WeaponPerks_RaysAndBeams.cs','WeaponPerks_ArenaAndSpells.cs','Plugin.cs')
foreach($name in $srcFiles){$compilerArgs+=(Join-Path $src $name)}
& $csc @compilerArgs 2>&1 | Tee-Object -FilePath $log -Append
if($LASTEXITCODE -ne 0 -or -not(Test-Path -LiteralPath $dll)){throw "Mod compilation failed. No mod installed. Send $log"}
Write-Host "Built: $dll"
Add-Content -LiteralPath $log -Value "Plugin compilation succeeded. DLL SHA256: $((Get-FileHash -LiteralPath $dll -Algorithm SHA256).Hash)"
if(-not $BuildOnly){
 if(Get-Process -Name BoplBattle -ErrorAction SilentlyContinue){throw 'Close Bopl Battle before installation; build succeeded.'}
 $dest=Join-Path $GameDir 'BepInEx\plugins\BoplDraft'
 New-Item -ItemType Directory -Path $dest -Force|Out-Null
 Copy-Item -LiteralPath $dll -Destination $dest -Force
 Write-Host "Installed: $dest"
 Write-Host 'Disable Rock Lab and other gameplay mods for a clean test.'
}
Write-Host "Build and tests report: $log"
