param([switch]$Driver)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
& "$PSScriptRoot\build.ps1" -Driver:$Driver
$scratch=[IO.Path]::GetFullPath((Join-Path $root '.build/app'))
$stage=Join-Path $scratch 'stage'
if([IO.Path]::GetFullPath($stage) -ine (Join-Path $scratch 'stage')){throw 'Invalid staging path'}
if(Test-Path -LiteralPath $stage){Remove-Item -LiteralPath $stage -Recurse -Force}
New-Item -ItemType Directory -Force $stage,(Join-Path $stage 'driver/pkg') | Out-Null
$release=Join-Path $root 'release'
Copy-Item "$release\StadiaToolBox.exe","$release\StadiaToolBox.exe.config" $stage
Copy-Item "$release\StadiaDevice.dll" $stage
if(Test-Path "$release\firmware"){Copy-Item "$release\firmware" $stage -Recurse}
Copy-Item "$root\driver\out\pkg\winstadia.dll","$root\driver\out\pkg\winstadia.inf" (Join-Path $stage 'driver/pkg')
Copy-Item "$root\driver\install.ps1" (Join-Path $stage 'driver')
if(Test-Path "$root\driver\sdp"){Copy-Item "$root\driver\sdp" (Join-Path $stage 'driver') -Recurse}
Copy-Item "$root\LICENSE","$root\UPSTREAM-README.md","$PSScriptRoot\USO.md" $stage
$driverIdentity=New-Object Text.StringBuilder
Get-ChildItem (Join-Path $root 'driver') -File | Where-Object {$_.Extension -in '.c','.cpp','.h','.inf','.ps1'} | Sort-Object Name | ForEach-Object {
    [void]$driverIdentity.Append($_.Name+"`n"+[IO.File]::ReadAllText($_.FullName).Replace("`r`n","`n")+"`n")
}
$identityHash=[Security.Cryptography.SHA256]::Create()
try {$fingerprint=[BitConverter]::ToString($identityHash.ComputeHash([Text.Encoding]::UTF8.GetBytes($driverIdentity.ToString()))).Replace('-','')} finally {$identityHash.Dispose()}
$fingerprint | Set-Content (Join-Path $stage 'Driver.sha256')
$sourceStage=Join-Path $scratch 'source'
if(Test-Path -LiteralPath $sourceStage){if([IO.Path]::GetFullPath($sourceStage) -ine (Join-Path $scratch 'source')){throw 'Invalid source path'};Remove-Item -LiteralPath $sourceStage -Recurse -Force}
New-Item -ItemType Directory -Force $sourceStage | Out-Null
foreach($name in @('app','driver','tests')){
    $target=Join-Path $sourceStage $name
    New-Item -ItemType Directory -Force $target | Out-Null
    Get-ChildItem (Join-Path $root $name) -File | Where-Object {$_.Extension -in '.cs','.c','.cpp','.h','.ps1','.inf','.manifest','.config','.md'} | Copy-Item -Destination $target
}
Copy-Item -LiteralPath "$PSScriptRoot\assets" -Destination (Join-Path $sourceStage 'app/assets') -Recurse
Copy-Item "$root\LICENSE","$root\UPSTREAM-README.md","$root\README*.md","$root\CHANGELOG.md" $sourceStage
Compress-Archive -Path "$sourceStage\*" -DestinationPath "$stage\Source.zip" -Force
$payload=Join-Path $scratch 'payload.zip'
Compress-Archive -Path "$stage\*" -DestinationPath $payload -Force
$hash=(Get-FileHash -LiteralPath $payload -Algorithm SHA256).Hash
$hashSource=Join-Path $scratch 'PayloadInfo.cs'
Set-Content -LiteralPath $hashSource -Value ('namespace StadiaStudio { public static class PayloadInfo { public const string Sha256="'+$hash+'"; } }') -Encoding utf8
$framework="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$refs=@('System.dll','System.Core.dll','System.Runtime.Serialization.dll','System.Xaml.dll','System.IO.Compression.dll','System.IO.Compression.FileSystem.dll','WPF\WindowsBase.dll','WPF\PresentationCore.dll','WPF\PresentationFramework.dll') | ForEach-Object { '/reference:'+(Join-Path $framework $_) }
$sources='Setup.cs','Ui.cs','Model.cs','InstallerActions.cs','I18n.cs','UpdatePackage.cs' | ForEach-Object {Join-Path $PSScriptRoot $_}
& "$framework\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /win32manifest:"$PSScriptRoot\app.manifest" /win32icon:"$PSScriptRoot\StadiaToolBox.ico" /out:"$release\StadiaToolBox.Setup.exe" /resource:"$payload,payload.zip" /resource:"$root\LICENSE,LICENSE" /resource:"$PSScriptRoot\assets\locales.tsv,locales.tsv" $refs $sources $hashSource
if($LASTEXITCODE){throw 'Installer compilation failed'}
Copy-Item "$PSScriptRoot\StadiaToolBox.exe.config" "$release\StadiaToolBox.Setup.exe.config"
Get-FileHash "$release\StadiaToolBox.Setup.exe" -Algorithm SHA256 | ForEach-Object { $_.Hash+'  StadiaToolBox.Setup.exe' } | Set-Content "$release\SHA256.txt"
Write-Output "Installer ready: $release\StadiaToolBox.Setup.exe"


# Application-only update: identical source and runtime files, no driver install.
$updateStage=Join-Path $scratch 'update-stage'
New-Item -ItemType Directory -Force $updateStage | Out-Null
foreach($name in @('StadiaToolBox.exe','StadiaToolBox.exe.config','StadiaDevice.dll','Source.zip','LICENSE','UPSTREAM-README.md','USO.md','Driver.sha256')){Copy-Item -LiteralPath (Join-Path $stage $name) -Destination $updateStage -Force}
$updatePayload=Join-Path $scratch 'update-payload.zip'
Compress-Archive -Path "$updateStage\*" -DestinationPath $updatePayload -Force
$updateHash=(Get-FileHash $updatePayload -Algorithm SHA256).Hash
Set-Content -LiteralPath $hashSource -Value ('namespace StadiaStudio { public static class PayloadInfo { public const string Sha256="'+$updateHash+'"; } }') -Encoding utf8
& "$framework\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /define:UPDATE_ONLY /win32manifest:"$PSScriptRoot\app.manifest" /win32icon:"$PSScriptRoot\StadiaToolBox.ico" /out:"$release\StadiaToolBox.Update.exe" /resource:"$updatePayload,payload.zip" /resource:"$root\LICENSE,LICENSE" /resource:"$PSScriptRoot\assets\locales.tsv,locales.tsv" $refs $sources $hashSource
if($LASTEXITCODE){throw 'Update compilation failed'}
Copy-Item "$PSScriptRoot\StadiaToolBox.exe.config" "$release\StadiaToolBox.Update.exe.config"
Copy-Item (Join-Path $stage 'Source.zip') (Join-Path $release 'StadiaToolBox-1.0.2-source.zip') -Force
@('StadiaToolBox.Setup.exe','StadiaToolBox.Update.exe','StadiaToolBox-1.0.2-source.zip') | ForEach-Object {$name=$_;(Get-FileHash (Join-Path $release $name) -Algorithm SHA256).Hash.ToLowerInvariant()+'  '+$name} | Set-Content (Join-Path $release 'SHA256SUMS.txt') -Encoding utf8
Write-Output "Update ready: $release\StadiaToolBox.Update.exe"
