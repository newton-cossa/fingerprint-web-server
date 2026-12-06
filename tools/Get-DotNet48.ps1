<#
.SYNOPSIS
    Downloads the Microsoft .NET Framework 4.8 offline installer that setup.iss bundles.

.DESCRIPTION
    The installer (~116 MB) is too large to keep in git. This script downloads it from Microsoft into
    the repository root, then checks its SHA-256 hash and Microsoft Authenticode signature. Run it once
    before compiling setup.iss.
#>
[CmdletBinding()]
param(
    [string]$Destination
)

$ErrorActionPreference = 'Stop'
if (-not $Destination) {
    # Windows PowerShell 5.1 does not populate $PSScriptRoot in parameter defaults.
    $Destination = Join-Path (Split-Path $PSScriptRoot -Parent) 'ndp48-x86-x64-allos-enu.exe'
}
$url      = 'https://go.microsoft.com/fwlink/?linkid=2088631'   # .NET Framework 4.8 offline installer
$sha256   = '0A3A390C47E639D0F7FC65B21195FEE6B7F65B066F80F70C60FAB191D14B7E40'

function Test-Installer([string]$path) {
    if (-not (Test-Path -LiteralPath $path)) { return $false }
    if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $sha256) { return $false }
    $sig = Get-AuthenticodeSignature -LiteralPath $path
    return ($sig.Status -eq 'Valid' -and $sig.SignerCertificate.Subject -like 'CN=Microsoft Corporation,*')
}

if (Test-Installer $Destination) {
    Write-Host "Already present and verified: $Destination"
    return
}

$temp = "$Destination.download"
Write-Host "Downloading .NET Framework 4.8 offline installer..."
$ProgressPreference = 'SilentlyContinue'
Invoke-WebRequest -Uri $url -OutFile $temp -UseBasicParsing

if (-not (Test-Installer $temp)) {
    Remove-Item -LiteralPath $temp -Force
    throw "Downloaded file failed the SHA-256 / Microsoft signature check; not used."
}
Move-Item -LiteralPath $temp -Destination $Destination -Force
Write-Host "Saved and verified: $Destination"
