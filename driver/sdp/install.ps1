# Installs the WinUSB driver for the controller's SDP mode (1FC9:0135), used to
# burn the FIELD_RETURN eFuse. Elevates itself; output goes to sdp-install.log.
param([switch]$Reconnect)
$ErrorActionPreference='Stop'
$log=Join-Path (Split-Path $PSScriptRoot -Parent) 'sdp-install.log'

$identity=[Security.Principal.WindowsIdentity]::GetCurrent()
$admin=[Security.Principal.WindowsBuiltInRole]::Administrator
if(-not ([Security.Principal.WindowsPrincipal]$identity).IsInRole($admin)) {
    $arguments='-NoProfile','-ExecutionPolicy','Bypass','-File',"`"$PSCommandPath`""
    if($Reconnect){$arguments+='-Reconnect'}
    $process=Start-Process powershell.exe -Verb RunAs -WindowStyle Hidden -Wait -PassThru -ArgumentList $arguments
    if(Test-Path $log){Get-Content $log}
    if($process.ExitCode -ne 0){throw "Installer failed: $($process.ExitCode)"}
    return
}

function Say([string]$text){ $text | Out-File -FilePath $log -Append -Encoding utf8; Write-Output $text }
Set-Content -Path $log -Value "SDP WinUSB driver installation" -Encoding utf8
$cer=Join-Path $PSScriptRoot 'stadia-sdp.cer'
$inf=Join-Path $PSScriptRoot 'SP_Blank_RT_Family.inf'
$cat=Join-Path $PSScriptRoot 'SP_Blank_RT_Family.cat'
foreach($f in @($cer,$inf,$cat)){ if(-not (Test-Path $f)){ throw "Missing driver package file: $f" } }

foreach($store in @('Root','TrustedPublisher')) {
    $out=& certutil.exe -addstore -f $store $cer 2>&1
    Say ("certutil -> "+$store+": "+($out -join ' '))
    if($LASTEXITCODE -ne 0){ throw "certutil failed for $store ($LASTEXITCODE)" }
}
$out=& pnputil.exe /add-driver $inf /install 2>&1
Say ("pnputil add-driver: "+($out -join ' '))
if($LASTEXITCODE -ne 0){ throw "pnputil failed ($LASTEXITCODE)" }
$out=& pnputil.exe /scan-devices 2>&1
Say ("pnputil scan-devices: "+($out -join ' '))
Say 'OK: WinUSB driver installed. Reconnect the controller in SDP mode.'