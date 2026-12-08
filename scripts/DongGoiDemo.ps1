<#
.SYNOPSIS
  Đóng gói BẢN CHẠY THỬ (demo): 1 file PCAdvisor_Demo.exe, không cần SQL Server, không cần cài .NET.
  Dữ liệu lưu trong file XML (thư mục DuLieu cạnh exe).
.EXAMPLE
  .\scripts\DongGoiDemo.ps1      # → publish\PCAdvisor_Demo_<phiên bản>_win-x64.zip
#>
$ErrorActionPreference = 'Stop'
$goc = Split-Path -Parent $PSScriptRoot
$csproj = Join-Path $goc 'demo\PCAdvisor.Demo\PCAdvisor.Demo.csproj'
$phienBan = ([xml](Get-Content $csproj -Raw -Encoding UTF8)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
$ten = "PCAdvisor_Demo_${phienBan}_win-x64"
$ra = Join-Path $goc "publish\$ten"

if (Test-Path $ra) { Remove-Item $ra -Recurse -Force }
dotnet publish $csproj -c Release -r win-x64 --self-contained true -o $ra --nologo -v q `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
    -p:DebugType=none -p:SatelliteResourceLanguages=vi
if ($LASTEXITCODE -ne 0) { throw 'Publish thất bại.' }

# Bản demo không đọc appsettings / runtimeconfig của project chính
Remove-Item (Join-Path $ra 'appsettings*.json'), (Join-Path $ra 'PCManagement.runtimeconfig.json') -ErrorAction SilentlyContinue
Copy-Item (Join-Path $goc 'demo\DOC_TRUOC.txt') $ra

$zip = "$ra.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path $ra -DestinationPath $zip -CompressionLevel Optimal
Write-Host ("==> Xong: {0} ({1:N1} MB)" -f $zip, ((Get-Item $zip).Length / 1MB)) -ForegroundColor Green
