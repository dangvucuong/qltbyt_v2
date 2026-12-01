[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string] $SettingsPath
)

$ErrorActionPreference = 'Stop'
$settings = Import-PowerShellDataFile -LiteralPath $SettingsPath
$licenseExe = Join-Path $PSScriptRoot 'app\QLTBYT.License.exe'

function Get-Setting([string] $Name) {
    $value = $settings[$Name]
    if ($value -isnot [string] -or [string]::IsNullOrWhiteSpace($value)) {
        throw "Thiếu cấu hình $Name."
    }
    return $value
}

function Get-LicensePath([string] $Name) {
    $value = Get-Setting $Name
    if ($value -notmatch '^[A-Za-z]:\\') {
        throw "$Name phải là đường dẫn tuyệt đối trên ổ đĩa của server."
    }
    return $value
}

$env:DOTNET_ENVIRONMENT = 'Production'
$env:ASPNETCORE_ENVIRONMENT = 'Production'
$env:License__EnableLocalAdmin = 'true'
$env:License__StatePath = Get-LicensePath 'StatePath'
$env:License__PrivateKeyPath = Get-LicensePath 'PrivateKeyPath'
$env:License__KeyId = Get-Setting 'KeyId'
$env:License__AdminKey = Get-Setting 'AdminKey'
$env:Kestrel__Endpoints__Proxy__Url = 'http://127.0.0.1:5187'
$env:Kestrel__Endpoints__Admin__Url = 'https://localhost:5186'
$env:Kestrel__Endpoints__Admin__Certificate__Path = Get-LicensePath 'AdminCertificatePath'
$env:Kestrel__Endpoints__Admin__Certificate__Password = Get-Setting 'AdminCertificatePassword'

if (-not (Test-Path -LiteralPath $licenseExe -PathType Leaf)) {
    throw 'Thiếu app/QLTBYT.License.exe trong bộ deploy.'
}
if ($env:License__AdminKey.Length -lt 32 -or $env:License__AdminKey.StartsWith('REPLACE_')) {
    throw 'Hãy đặt khóa quản trị ngẫu nhiên dài ít nhất 32 ký tự.'
}
if ($env:Kestrel__Endpoints__Admin__Certificate__Password -eq 'REPLACE_WITH_PFX_PASSWORD') {
    throw 'Hãy nhập mật khẩu của chứng chỉ HTTPS localhost.'
}
foreach ($path in @($env:License__PrivateKeyPath, $env:Kestrel__Endpoints__Admin__Certificate__Path)) {
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
        throw "Không tìm thấy tệp cấu hình: $path"
    }
}

Push-Location (Split-Path -Parent $licenseExe)
try {
    & $licenseExe
    exit $LASTEXITCODE
} finally {
    Pop-Location
}
