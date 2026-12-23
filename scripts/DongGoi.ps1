<#
.SYNOPSIS
  Đóng gói bản phát hành PC Advisor: một file PCManagement.exe, máy cửa hàng KHÔNG cần cài .NET.
  Mở exe là phần mềm tự tìm và bật SQL Server trên máy, tạo CSDL rồi kết nối.
.EXAMPLE
  .\scripts\DongGoi.ps1                 # → publish\PCAdvisor_<phiên bản>_win-x64.zip
  .\scripts\DongGoi.ps1 -KhongNen       # chỉ tạo thư mục, không nén
#>
param(
    [string]$CauHinh = 'Release',
    [switch]$KhongNen
)
$ErrorActionPreference = 'Stop'
$goc = Split-Path -Parent $PSScriptRoot
$csproj = Join-Path $goc 'src\PCManagement.WPF\PCManagement.WPF.csproj'
$phienBan = ([xml](Get-Content $csproj -Raw -Encoding UTF8)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
$ten = "PCAdvisor_${phienBan}_win-x64"
$ra = Join-Path $goc "publish\$ten"

Write-Host "==> Chạy test trước khi đóng gói" -ForegroundColor Cyan
dotnet test (Join-Path $goc 'PCManagement.sln') -c $CauHinh --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Test thất bại – dừng đóng gói.' }

Write-Host "==> Publish $ten" -ForegroundColor Cyan
if (Test-Path $ra) { Remove-Item $ra -Recurse -Force }
dotnet publish $csproj -c $CauHinh -r win-x64 --self-contained true -o $ra --nologo -v q `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:PublishReadyToRun=true -p:DebugType=none -p:SatelliteResourceLanguages=vi
if ($LASTEXITCODE -ne 0) { throw 'Publish thất bại.' }

# Cấu hình riêng của máy dev không đi theo gói; kèm file mẫu để cửa hàng tự sửa chuỗi kết nối
Remove-Item (Join-Path $ra 'appsettings.Local.json') -ErrorAction SilentlyContinue
Copy-Item (Join-Path $goc 'src\PCManagement.WPF\appsettings.Local.example.json') $ra
Copy-Item (Join-Path $goc 'docs\HuongDanCaiDat.md') $ra
Copy-Item (Join-Path $goc 'docs\HuongDanKetNoiWifi.md') $ra
Copy-Item (Join-Path $goc 'database\02_TaoTaiKhoanNhanVien.sql') $ra

if (-not $KhongNen) {
    $zip = "$ra.zip"
    if (Test-Path $zip) { Remove-Item $zip -Force }
    Compress-Archive -Path "$ra\*" -DestinationPath $zip -CompressionLevel Optimal
    Write-Host ("==> Xong: {0} ({1:N1} MB)" -f $zip, ((Get-Item $zip).Length / 1MB)) -ForegroundColor Green
} else {
    Write-Host "==> Xong: $ra" -ForegroundColor Green
}
