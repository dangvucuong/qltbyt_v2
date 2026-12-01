[CmdletBinding()]
param(
    [string] $Dotnet = 'dotnet'
)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$output = Join-Path $repo 'artifacts\license-win-x64'
New-Item -ItemType Directory -Path $output -Force | Out-Null
& $Dotnet publish (Join-Path $repo 'QLTBYT.License\QLTBYT.License.csproj') -c Release -r win-x64 --self-contained true -o (Join-Path $output 'app')
if ($LASTEXITCODE -ne 0) { throw 'Không publish được dịch vụ cấp phép.' }

Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Start-License.ps1') -Destination $output
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'license-settings.example.psd1') -Destination $output
Copy-Item -LiteralPath (Join-Path $repo 'docs\PHUONG_AN_LICENSE_TU_XA.md') -Destination $output
$proxy = Join-Path $output 'iis-proxy'
New-Item -ItemType Directory -Path $proxy -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'iis-proxy\web.config') -Destination $proxy
Write-Host "Bo deploy: $output"
