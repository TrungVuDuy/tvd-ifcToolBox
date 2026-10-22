<#
  Builds IfcToolbox-setup-win-x64.exe from a published desktop app folder.

    dotnet publish IfcToolbox.App -c Release -p:DebugType=none -o publish/IfcToolbox-app-win-x64
    ./installer/build-installer.ps1 -Version 2.0.0-preview.3

  Uses Inno Setup's compiler (ISCC.exe) when one is installed. Otherwise downloads Inno Setup
  7.1.0 from its GitHub release, checks it against the SHA-256 below and installs it for the
  current user, which is what happens on the GitHub Actions runners.
#>
param(
    [Parameter(Mandatory)] [string] $Version,
    [string] $AppFolder = 'publish/IfcToolbox-app-win-x64',
    [string] $OutputFolder = 'publish'
)
$ErrorActionPreference = 'Stop'

$innoUrl = 'https://github.com/jrsoftware/issrc/releases/download/is-7_1_0/innosetup-7.1.0-x64.exe'
$innoSha256 = '0362A383ED217D4C4239B5933866DD96D3EB2102737DA92F80F6057A4B40DF2F'

function Find-Iscc {
    $command = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    if ($command) { return $command.Source }
    $candidates = @(
        "$env:LOCALAPPDATA\Programs\Inno Setup 7\ISCC.exe",
        "${env:ProgramFiles}\Inno Setup 7\ISCC.exe",
        "${env:ProgramFiles(x86)}\Inno Setup 7\ISCC.exe",
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
    )
    return $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
}

$iscc = Find-Iscc
if (-not $iscc) {
    $setup = Join-Path ([IO.Path]::GetTempPath()) 'innosetup-7.1.0-x64.exe'
    Write-Host "Inno Setup not found; downloading $innoUrl"
    Invoke-WebRequest $innoUrl -OutFile $setup
    $hash = (Get-FileHash $setup -Algorithm SHA256).Hash
    if ($hash -ne $innoSha256) { throw "Inno Setup download has SHA-256 $hash, expected $innoSha256" }
    $install = Start-Process $setup -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', '/CURRENTUSER', '/NOICONS' -Wait -PassThru
    if ($install.ExitCode -ne 0) { throw "Inno Setup did not install (exit code $($install.ExitCode))" }
    $iscc = Find-Iscc
    if (-not $iscc) { throw 'Inno Setup was installed but ISCC.exe was not found' }
}

if (-not (Test-Path (Join-Path $AppFolder 'IfcToolbox.exe'))) { throw "No IfcToolbox.exe in $AppFolder; publish the app first" }
New-Item -ItemType Directory -Force $OutputFolder | Out-Null
$script = Join-Path $PSScriptRoot 'IfcToolbox.iss'
& $iscc /Q "/DAppVersion=$Version" "/DFileVersion=$(($Version -split '[-+]')[0])" "/DSourceDir=$((Resolve-Path $AppFolder).Path)" "/O$((Resolve-Path $OutputFolder).Path)" $script
if ($LASTEXITCODE -ne 0) { throw "ISCC failed with exit code $LASTEXITCODE" }
$output = Join-Path $OutputFolder 'IfcToolbox-setup-win-x64.exe'
Write-Host ("Built {0} ({1:N1} MB)" -f $output, ((Get-Item $output).Length / 1MB))
