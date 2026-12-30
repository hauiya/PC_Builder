<#
.SYNOPSIS
  Đóng gói bản phát hành PC Advisor: một file PCManagement.exe, máy cửa hàng KHÔNG cần cài .NET.
  Lần đầu mở exe, phần mềm hỏi máy này là máy chủ hay máy nhân viên; chỉ máy chủ mới tìm SQL Server và tạo CSDL trống.
  Cạnh exe có PCManagement.DuLieu.dll (nạp nhanh 95 linh kiện) và go-cai-dat.txt (danh sách file để gỡ cài đặt).
.DESCRIPTION
  Muốn gói chạy được trên máy chưa có SQL Server thì đặt 3 file vào publish\bo-cai trước khi đóng gói
  (nặng 80 MB nên không đưa lên Git). Thiếu file nào thì gói vẫn tạo được nhưng không kèm LocalDB.
    SqlLocalDB.msi         https://download.microsoft.com/download/3/8/d/38de7036-2433-4207-8eae-06e247e17b25/SqlLocalDB.msi
    VC_redist.x64.exe      https://aka.ms/vs/17/release/vc_redist.x64.exe   (LocalDB cần, bộ cài của nó không kèm)
    DieuKhoan_LocalDB.txt  điều khoản sử dụng LocalDB, lấy từ SqlLocalDB.msi (License_SqlLocalDB_1033.txt)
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

# Bộ cài kèm theo phải còn nguyên chữ ký của Microsoft, vì phần mềm sẽ chạy nó trên máy người dùng
$boCai = Join-Path $goc 'publish\bo-cai'
$thieu = 'SqlLocalDB.msi', 'VC_redist.x64.exe', 'DieuKhoan_LocalDB.txt' | Where-Object { -not (Test-Path (Join-Path $boCai $_)) }
if ($thieu) {
    Write-Warning "Gói này KHÔNG kèm LocalDB vì publish\bo-cai thiếu: $($thieu -join ', '). Xem đầu file script để biết tải ở đâu."
} else {
    foreach ($file in 'SqlLocalDB.msi', 'VC_redist.x64.exe') {
        $ck = Get-AuthenticodeSignature (Join-Path $boCai $file)
        if ($ck.Status -ne 'Valid' -or $ck.SignerCertificate.Subject -notmatch 'O=Microsoft Corporation,') { throw "$file không có chữ ký hợp lệ của Microsoft." }
    }
}

Write-Host "==> Chạy test trước khi đóng gói" -ForegroundColor Cyan
dotnet test (Join-Path $goc 'PCManagement.sln') -c $CauHinh --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Test thất bại – dừng đóng gói.' }

Write-Host "==> Publish $ten" -ForegroundColor Cyan
# Xóa gói cùng phiên bản đã đóng trước đó. Làm trước khi build để khỏi mất vài phút rồi mới hỏng ở bước nén
foreach ($cu in @($ra) + $(if (-not $KhongNen) { "$ra.zip" }) | Where-Object { Test-Path $_ }) {
    try { Remove-Item $cu -Recurse -Force }
    catch { throw "Không xóa được gói cũ $cu. Phần mềm diệt virus có thể đang chặn script xóa file, hãy xóa tay rồi chạy lại. ($($_.Exception.Message))" }
}
dotnet publish $csproj -c $CauHinh -r win-x64 --self-contained true -o $ra --nologo -v q `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:PublishReadyToRun=true -p:DebugType=none -p:SatelliteResourceLanguages=vi
if ($LASTEXITCODE -ne 0) { throw 'Publish thất bại.' }

# Cấu hình riêng của máy dev không đi theo gói; kèm file mẫu để cửa hàng tự sửa chuỗi kết nối
Remove-Item (Join-Path $ra 'appsettings.Local.json') -ErrorAction SilentlyContinue
Copy-Item (Join-Path $goc 'src\PCManagement.WPF\appsettings.Local.example.json') $ra
Copy-Item (Join-Path $goc 'docs\huong-dan\HuongDanCaiDat.md') $ra
Copy-Item (Join-Path $goc 'docs\huong-dan\HuongDanKetNoiWifi.md') $ra
Copy-Item (Join-Path $goc 'database\02_TaoTaiKhoanNhanVien.sql'), (Join-Path $goc 'database\03_ChuCuaHangQuenMatKhau.sql') $ra
# README của phiên bản đang đóng gói (2.4.0 → docs\phien-ban\V2.4.md) kèm ảnh so sánh
$readme = Join-Path $goc ("docs\phien-ban\V{0}.md" -f ($phienBan -replace '^(\d+\.\d+).*', '$1'))
if (Test-Path $readme) {
    Copy-Item $readme (Join-Path $ra 'README.md')
    if (Select-String $readme -Pattern 'anh-so-sanh/' -Quiet) { Copy-Item (Join-Path $goc 'docs\phien-ban\anh-so-sanh') $ra -Recurse }
}
if (-not $thieu) { Copy-Item $boCai (Join-Path $ra 'CaiDat') -Recurse }

# File nạp nhanh dữ liệu phải nằm cạnh exe, không bị gộp vào trong
if (-not (Test-Path (Join-Path $ra 'PCManagement.DuLieu.dll'))) { throw 'Gói thiếu PCManagement.DuLieu.dll.' }

# Chức năng gỡ cài đặt chỉ xóa đúng các file có trong danh sách này
$danhSach = Get-ChildItem $ra -Recurse -File | ForEach-Object { $_.FullName.Substring($ra.Length + 1) } | Sort-Object
Set-Content (Join-Path $ra 'go-cai-dat.txt') $danhSach -Encoding UTF8

if (-not $KhongNen) {
    $zip = "$ra.zip"
    Compress-Archive -Path "$ra\*" -DestinationPath $zip -CompressionLevel Optimal
    Write-Host ("==> Xong: {0} ({1:N1} MB)" -f $zip, ((Get-Item $zip).Length / 1MB)) -ForegroundColor Green
} else {
    Write-Host "==> Xong: $ra" -ForegroundColor Green
}
