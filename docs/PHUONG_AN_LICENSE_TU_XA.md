# Giấy phép kiểm tra từ xa

**Trạng thái:** đã có dịch vụ cấp phép độc lập trong `QLTBYT.License` và bộ kiểm tra trong API bệnh viện.

Tài liệu này dùng để cài mới, chuyển máy chủ cấp phép và kiểm tra lại từ API bệnh viện. Các đường dẫn và domain trong lệnh là ví dụ. Thay chúng bằng giá trị của môi trường đang triển khai.

## Hợp đồng phiếu ký v1

Gọi `POST /api/licenses/check` với JSON có trường `installationId` (UUID). Phản hồi JSON chứa `ticket` dạng JWS Compact. Header gồm `alg: RS256`, `kid` và `typ: qltbyt-license+jwt`. Máy nhận chỉ dùng khóa công khai đã được tin cậy tương ứng với `kid`.

Payload gồm `version` (1), `issuer` (`qltbyt-license`), `audience` (`qltbyt-hospital-api`), `installationId`, `status`, `stateVersion`, `issuedAtUtc`, `licenseExpiresAtUtc` và `offlineUntilUtc`. Các mốc giờ dùng ISO 8601 UTC.

- `stateVersion` bắt đầu từ 0 và tăng sau mỗi thay đổi quản trị. Trong cùng phiên bản, xét tiếp `issuedAtUtc` để loại phiếu cũ hơn.
- Với `active`, `offlineUntilUtc = min(issuedAtUtc + 72 giờ, licenseExpiresAtUtc)`. Đến đúng mốc là hết thời gian dự phòng.
- Các trạng thái còn lại có `offlineUntilUtc: null`. Hạn giấy phép có thể là `null` với mã chưa được cấp.

| Tình huống | API bệnh viện áp dụng |
| --- | --- |
| Phiếu `active` hợp lệ và còn hạn | Cho phép nghiệp vụ, lưu phiếu. |
| Phiếu `pending` hợp lệ | Chặn nghiệp vụ, hiển thị mã cài đặt và trạng thái chờ cấp. |
| Phiếu `expired` hoặc `revoked` hợp lệ | Chặn cả phiên đang đăng nhập, lưu phiếu mới. |
| Timeout, mất mạng, lỗi máy chủ hoặc phản hồi không hợp lệ | Giữ phiếu cuối đã xác minh. Chỉ cho phép nếu phiếu là `active` và còn trong thời gian dự phòng. |
| Không có phiếu dùng được hoặc đã đến hạn dự phòng | Chặn nghiệp vụ, vẫn cho phép đọc trạng thái và mã cài đặt. |
| Không xác định được thời gian đáng tin cậy sau khi đồng hồ bị chỉnh lùi | Yêu cầu xác minh trực tuyến. |

Khi kiểm tra offline qua lần khởi động lại, đối chiếu đồng hồ hệ thống với mốc đã lưu. Trong cùng tiến trình, dùng bộ đếm thời gian đơn điệu. Qua lần khởi động lại, mức bảo đảm phụ thuộc vào độ tin cậy của đồng hồ và dữ liệu cục bộ.

## Chạy dịch vụ cấp phép trên máy dev

Dùng SDK .NET 10 để build riêng dịch vụ cấp phép. API bệnh viện vẫn dùng .NET 7. Để thử đầy đủ, mở ba cửa sổ Windows PowerShell từ thư mục gốc project. Giữ hai tiến trình đầu chạy trong lúc kiểm tra.

### Cửa sổ 1 — Dịch vụ cấp phép

```powershell
dotnet dev-certs https --trust
$licenseDevDir = Join-Path $env:TEMP ('qltbyt-license-' + [guid]::NewGuid())
dotnet run --project QLTBYT.License -- generate-keys $licenseDevDir
$env:License__PrivateKeyPath = Join-Path $licenseDevDir 'private.pem'
$env:License__StatePath = Join-Path $licenseDevDir 'state.json'
$env:License__KeyId = 'dev-1'
$adminSecret = Read-Host 'Nhap khoa quan tri dev (toi thieu 32 ky tu)' -AsSecureString
$env:License__AdminKey = ([pscredential]::new('dev', $adminSecret)).GetNetworkCredential().Password
$env:License__EnableLocalAdmin = 'true'
$licenseDevDir
dotnet run --project QLTBYT.License --no-launch-profile -- --urls 'https://localhost:5186'
```

Tạo khóa quản trị ngẫu nhiên bằng đoạn PowerShell ở phần triển khai bên dưới. Nếu đóng cửa sổ, có thể chạy lại bằng thư mục dev cũ và một khóa quản trị mới. Giữ `private.pem`, `public.pem`, `state.json` nếu đã có và `KeyId` cũ, bỏ qua `generate-keys`. Nếu dùng thư mục mới thì cần chép đường dẫn mới sang cửa sổ 2 và cấp lại mã thử.

### Cửa sổ 2 — API bệnh viện

```powershell
$licenseDevDir = Read-Host 'Nhap duong dan thu muc license tu cua so 1'
$env:ASPNETCORE_ENVIRONMENT = 'Production'
$env:DOTNET_ENVIRONMENT = 'Production'
$env:HospitalLicense__InstallationId = [guid]::NewGuid().ToString()
$env:HospitalLicense__CheckUrl = 'https://localhost:5186/api/licenses/check'
$env:HospitalLicense__KeyId = 'dev-1'
$env:HospitalLicense__PublicKeyPath = Join-Path $licenseDevDir 'public.pem'
$env:HospitalLicense__CachePath = Join-Path $licenseDevDir 'hospital-cache.json'
dotnet run --project QLTBYT.API --no-launch-profile -- --urls 'http://127.0.0.1:8016'
```

Giữ nguyên UUID đã thử khi khởi động lại. Dòng `[guid]::NewGuid()` chỉ dùng cho lượt thử với mã mới. Để thử đăng nhập và nghiệp vụ, API còn cần cấu hình SQL dev đúng. Lỗi SQL khi khởi động có thể xuất hiện cùng lúc với HTTP 200 từ dịch vụ cấp phép. Kiểm tra `/api/license/status` để biết API bệnh viện đã xác minh được phiếu hay chưa.

### Cửa sổ 3 — Kiểm tra và cấp thử

```powershell
$statusUrl = 'http://127.0.0.1:8016/api/license/status'
$status = Invoke-RestMethod -Uri $statusUrl -TimeoutSec 10
$status
$id = $status.installationId
```

Với UUID mới và kết nối đúng, kết quả ban đầu là `pending`. Mở trang quản trị trên máy chạy dịch vụ, đăng nhập bằng khóa ở cửa sổ 1 rồi cấp dùng thử cho UUID đó. Có thể cấp bằng PowerShell trên cùng máy. Chỉ chạy `trial` nếu chưa cấp qua giao diện.

```powershell
$adminUrl = "https://localhost:5186/api/admin/licenses/$id"
$adminKey = Read-Host 'Nhap khoa quan tri cua dich vu dang chay' -AsSecureString
$headers = @{ Authorization = 'Bearer ' + ([pscredential]::new('license', $adminKey)).GetNetworkCredential().Password }
Invoke-RestMethod -Uri $adminUrl -Headers $headers -TimeoutSec 10
Invoke-RestMethod -Uri "$adminUrl/trial" -Method Post -Headers $headers `
    -ContentType 'application/json' -Body '{}' -TimeoutSec 10
Remove-Variable headers, adminKey
```

Sau khi cấp, chờ lần kiểm tra tiếp theo hoặc khởi động lại cửa sổ 2 bằng lệnh `dotnet run` ở trên trong cùng cửa sổ. Chạy lại `Invoke-RestMethod -Uri $statusUrl -TimeoutSec 10` và đối chiếu `active` cùng UUID. [Trang quản trị](https://localhost:5186/admin) dùng chung quy trình với bản server.

## Quản trị giấy phép qua giao diện

Trên máy cấp phép, mở `https://localhost:5186/admin` và đăng nhập bằng `AdminKey` đang cấu hình. Tìm và lọc theo tên, mã bệnh viện, UUID cài đặt hoặc trạng thái. Để thêm hồ sơ, tra cứu UUID, nhập tên và mã bệnh viện rồi bấm **Lưu hồ sơ bệnh viện**. Trang chi tiết hiển thị loại giấy phép, ngày cấp, hạn, lần kiểm tra gần nhất và lịch sử cập nhật. Hồ sơ từ trước có thể để trống loại và ngày cấp.

- **Cấp thử 6 tháng** áp dụng cho mã mới, tính từ lúc cấp.
- **Cấp chính thức**, **Chuyển sang chính thức** và **Gia hạn / mở lại** dùng hạn do quản trị viên chọn. Gia hạn có thể mở lại mã đã thu hồi.
- **Thu hồi** thay đổi trạng thái ở máy cấp phép. API bệnh viện áp dụng sau lần kiểm tra thành công tiếp theo.

API quản trị tại máy cấp phép nhận `Authorization: Bearer <AdminKey>`. `GET /api/admin/licenses/{installationId}` xem trạng thái và lần kiểm tra cuối. `POST /api/admin/licenses/{installationId}/{action}` nhận `trial`, `issue`, `convert`, `renew` hoặc `revoke`. Gửi `Content-Type: application/json` với mỗi lệnh POST trên PowerShell. Dùng `{}` cho `trial` và `revoke`, hoặc JSON chứa `expiresAtUtc` theo ISO 8601 cho `issue`, `convert` và `renew`. Chỉ gọi API quản trị qua HTTPS localhost trong phiên quản trị.

Trang quản trị chỉ phục vụ qua HTTPS trên localhost và mặc định tắt. API bệnh viện nhận thay đổi ở lần kiểm tra kế tiếp hoặc khi khởi động lại.

## Deploy Windows Server x64, quản trị qua Remote Desktop

Bộ deploy dùng .NET 10 LTS dạng self-contained. Server chạy trực tiếp tệp thực thi, không cần cài thêm .NET runtime hay SQL. IIS chỉ làm reverse proxy cho API kiểm tra công khai. Bản publish cần được tạo lại và cập nhật khi có bản vá runtime.

1. **Đóng gói trên máy build.** Chạy `powershell -NoProfile -File .\deploy\license\Publish-License.ps1` với SDK .NET 10. Script tạo `artifacts/license-win-x64`. Có thể truyền `-Dotnet <đường-dẫn-dotnet.exe>` nếu dùng SDK riêng. Sao chép bộ deploy lên server, ví dụ `D:\QLTBYT-License`.
2. **Chuẩn bị thư mục dữ liệu.** Đặt `license-settings.psd1` (sao chép từ tệp mẫu), `private.pem` và `state.json` ngoài bộ deploy và ngoài thư mục IIS. Nếu chuyển từ máy đang cấp phép, dừng máy cấp phép cũ trước khi sao chép dữ liệu cuối cùng. Giữ đúng cặp khóa ký và `KeyId`. Nếu cài mới, chạy `app\QLTBYT.License.exe generate-keys D:\QLTBYT-License-Data` một lần. Cấp quyền đọc cấu hình và khóa riêng, quyền ghi thư mục trạng thái cho tài khoản chạy tác vụ; giới hạn các quyền đó cho tài khoản này và quản trị viên. Dùng khóa quản trị mới, ngẫu nhiên. Sao lưu tệp trạng thái và khóa riêng.
3. **Chuẩn bị chứng chỉ quản trị.** Dùng chứng chỉ PFX có tên `localhost`, được trình duyệt trong phiên Remote Desktop tin cậy. Điền đường dẫn và mật khẩu PFX vào cấu hình riêng của server. Có thể dùng CA nội bộ hoặc tạo chứng chỉ tự ký chỉ cho localhost bằng các lệnh bên dưới. Chứng chỉ của domain công khai được cấu hình riêng trên IIS.
4. **Chạy thử dịch vụ.** Trên server, gọi `Start-License.ps1` với tệp cấu hình riêng. Script mở HTTPS quản trị tại `localhost:5186` và HTTP nội bộ tại `127.0.0.1:5187`. Trong trình duyệt trên server, mở `https://localhost:5186/admin` và đăng nhập bằng khóa quản trị. Sau khi chạy thử, dừng phiên chạy tay rồi đăng ký một tác vụ Windows Task Scheduler kích hoạt lúc khởi động, chạy kể cả khi người dùng không đăng nhập và khởi động lại khi lỗi. Chỉ chạy một phiên vì dịch vụ khóa tệp trạng thái.
5. **Cấu hình IIS.** Bật URL Rewrite và ARR proxy. Tạo site riêng cho domain license, trỏ thư mục vật lý tới `iis-proxy` trong bộ deploy và thêm binding HTTPS cho domain. Mẫu `web.config` chỉ chuyển tiếp `POST /api/licenses/check` qua HTTPS và trả 404 cho đường dẫn khác. Bệnh viện chỉ cần gọi HTTPS cổng 443 của domain. Các cổng 5186 và 5187 giữ ở loopback.
6. **Nghiệm thu.** Từ một máy bên ngoài, thử API kiểm tra với UUID QA đã cấp và xác nhận nhận phiếu đã ký. Kiểm tra `/admin` và `/api/admin/licenses` trên domain công khai đều trả 404. Sau đó cập nhật `HospitalLicense__CheckUrl` tại API bệnh viện demo và xác nhận trạng thái hoạt động qua việc khởi động lại cả hai dịch vụ.

Đóng gói từ thư mục gốc project trên máy build. Sau khi sao chép, chạy phần chuẩn bị dưới đây trên máy cấp phép mới.

```powershell
powershell -NoProfile -File .\deploy\license\Publish-License.ps1
```

```powershell
$licenseApp = 'D:\QLTBYT-License'
$licenseData = 'D:\QLTBYT-License-Data'
New-Item -ItemType Directory -Path $licenseData -Force | Out-Null
$settingsPath = Join-Path $licenseData 'license-settings.psd1'
if (-not (Test-Path -LiteralPath $settingsPath)) {
    Copy-Item -LiteralPath (Join-Path $licenseApp 'license-settings.example.psd1') -Destination $settingsPath
}
# Chỉ chạy generate-keys cho cài mới. Khi chuyển server, dùng cặp khóa cũ.
& (Join-Path $licenseApp 'app\QLTBYT.License.exe') generate-keys $licenseData
```

Sao chép tệp mẫu khi chưa có `license-settings.psd1`. Điền các trường dưới đây trong tệp riêng của máy cấp phép. Với cài mới, `StatePath` là đường dẫn dự kiến. Dịch vụ tự tạo `state.json` khi lưu hồ sơ hoặc cấp lần đầu.

| Trường | Giá trị mẫu hoặc cách lấy |
| --- | --- |
| `StatePath` | `D:\QLTBYT-License-Data\state.json` |
| `PrivateKeyPath` | `D:\QLTBYT-License-Data\private.pem` từ cặp khóa đã chuẩn bị |
| `KeyId` | `license-1` cho cài mới, hoặc giá trị cũ khi chuyển server. Ghi đúng giá trị này trong cấu hình API bệnh viện. |
| `AdminKey` | Khóa ngẫu nhiên, dùng để vào trang quản trị. Có thể đổi khóa này mà vẫn giữ nguyên các giấy phép đã cấp. |
| `AdminCertificatePath` | `D:\QLTBYT-License-Data\localhost.pfx` |
| `AdminCertificatePassword` | Mật khẩu đã nhập khi xuất file `.pfx`. |

PowerShell 5.1 tạo khóa quản trị 32 byte. Chạy trên máy tin cậy, lưu giá trị vào tệp cấu hình riêng và nơi quản lý mật khẩu. Giữ khóa ngoài Git, log và nội dung chia sẻ.

```powershell
$adminBytes = New-Object byte[] 32
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
try { $rng.GetBytes($adminBytes) } finally { $rng.Dispose() }
[Convert]::ToBase64String($adminBytes)
```

Ví dụ tạo PFX để thử quản trị cục bộ, chạy trong phiên Remote Desktop của người quản trị. Tạo thư mục dữ liệu và phân quyền trước.

```powershell
$licenseData = 'D:\QLTBYT-License-Data'
$cert = New-SelfSignedCertificate -DnsName 'localhost' -Type SSLServerAuthentication -CertStoreLocation 'Cert:\CurrentUser\My'
$password = Read-Host 'Nhap mat khau PFX' -AsSecureString
Export-PfxCertificate -Cert $cert -FilePath (Join-Path $licenseData 'localhost.pfx') -Password $password
Export-Certificate -Cert $cert -FilePath (Join-Path $licenseData 'localhost.cer')
Import-Certificate -FilePath (Join-Path $licenseData 'localhost.cer') -CertStoreLocation 'Cert:\CurrentUser\Root'
```

Lệnh chạy thử, cũng là lệnh để cấu hình trong Windows Task Scheduler:

```powershell
powershell -NoProfile -File D:\QLTBYT-License\Start-License.ps1 -SettingsPath D:\QLTBYT-License-Data\license-settings.psd1
```

Trong Task Scheduler, đặt **Program/script** là `powershell.exe` và **Add arguments** là `-NoProfile -File "D:\QLTBYT-License\Start-License.ps1" -SettingsPath "D:\QLTBYT-License-Data\license-settings.psd1"`. Chọn chạy lúc Windows khởi động và kể cả khi người dùng chưa đăng nhập. Cho phép chạy lâu dài, tự khởi động lại khi lỗi và chỉ chạy một phiên.

Với IIS, tạo bản ghi DNS của domain trỏ về IIS và dùng chứng chỉ HTTPS còn hạn, được máy bệnh viện tin cậy, có tên khớp domain. Dùng SNI nếu nhiều site HTTPS dùng chung IP và cổng 443. Thư mục web của site cấp phép chỉ là `D:\QLTBYT-License\iis-proxy`. `web.config` trong đó phục vụ reverse proxy của dịch vụ cấp phép. Frontend bệnh viện và backend bệnh viện có cấu hình IIS riêng.

## Cấu hình API bệnh viện

Nếu API bệnh viện và dịch vụ cấp phép nằm trên **hai máy khác nhau**, đặt `CheckUrl` thành địa chỉ HTTPS của dịch vụ cấp phép, ví dụ `https://license.example.com/api/licenses/check`. Domain có thể là DNS nội bộ qua VPN nếu máy API bệnh viện phân giải và truy cập được, đồng thời tin cậy chứng chỉ HTTPS. `localhost` luôn trỏ về máy đang chạy lệnh hoặc API. Chỉ dùng `https://localhost:5186/api/licenses/check` khi cả hai dịch vụ chạy cùng máy và API IIS tin cậy chứng chỉ localhost. Trang quản trị vẫn truy cập bằng `https://localhost:5186/admin` từ phiên Remote Desktop trên máy cấp phép.

Trong môi trường `Production`, cấu hình các biến môi trường sau trước khi khởi động API. Có thể dùng mục `HospitalLicense` trong `appsettings.Production.json` với tên tương ứng sau dấu `__`. Biến môi trường IIS ghi đè giá trị trong JSON. Chỉ chuyển `public.pem` sang máy API bệnh viện.

| Biến | Giá trị |
| --- | --- |
| `HospitalLicense__InstallationId` | UUID cố định đã cấp cho bệnh viện. Giữ lại khi nâng cấp. |
| `HospitalLicense__CheckUrl` | URL HTTPS đầy đủ của `/api/licenses/check`. |
| `HospitalLicense__KeyId` | Giá trị `kid` của khóa ký tại máy chủ cấp phép. |
| `HospitalLicense__PublicKeyPath` | Đường dẫn tuyệt đối tới khóa công khai PEM. |
| `HospitalLicense__CachePath` | Đường dẫn tuyệt đối tới tệp cache riêng của API, ngoài các thư mục phục vụ tệp tĩnh. Tài khoản dịch vụ cần quyền ghi. |

Ví dụ mục cấu hình để gộp vào `appsettings.Production.json` đang dùng. Với bệnh viện đã cài, giữ UUID hiện tại. Với bệnh viện mới, tạo UUID một lần bằng `[guid]::NewGuid().ToString()`, dùng cùng UUID khi đăng ký trên trang quản trị và ghi vào hồ sơ triển khai. Tài khoản IIS App Pool cần quyền đọc `public.pem` và quyền ghi thư mục cache.

```json
{
  "HospitalLicense": {
    "InstallationId": "f9cd804d-184a-40e7-9a3a-a0b141845621",
    "CheckUrl": "https://license.example.com/api/licenses/check",
    "KeyId": "license-1",
    "PublicKeyPath": "D:\\QLTBYT-Hospital-Data\\public.pem",
    "CachePath": "D:\\QLTBYT-Hospital-Data\\hospital-cache.json"
  }
}
```

Recycle App Pool của API bệnh viện sau khi đổi cấu hình. Trình duyệt vẫn gọi API bệnh viện như trước. Nếu frontend và API đang dùng chung cổng IIS nhờ reverse proxy, kiểm tra trạng thái qua địa chỉ frontend tại `/api/license/status`. Ví dụ demo dùng cổng `8017` và chuyển `/api` vào API cổng `8016`. Đường gọi từ **API bệnh viện sang dịch vụ cấp phép** lấy từ `CheckUrl`.

API kiểm tra ngay khi khởi động và định kỳ 30 phút, với timeout 10 giây. `GET /api/license/status` trả `{ status, installationId }`. Khi giấy phép không cho phép truy cập, API nghiệp vụ, đăng nhập và tệp tĩnh do API phục vụ trả `503` cùng dữ liệu này. Endpoint ping vẫn phục vụ giám sát. Các trạng thái hiển thị gồm `active`, `pending`, `expired`, `revoked` và `unverified`.

## Kiểm tra bằng PowerShell trên server

### 1. Từ máy cấp phép, kiểm tra dịch vụ và lấy phiếu

```powershell
$installationId = Read-Host 'Nhap UUID cua ban cai QA hoac benh vien'
$body = @{ installationId = $installationId } | ConvertTo-Json -Compress
$ticketResponse = Invoke-RestMethod -Uri 'https://localhost:5186/api/licenses/check' `
    -Method Post -ContentType 'application/json' -Body $body -TimeoutSec 10
[bool]$ticketResponse.ticket
```

`True` xác nhận dịch vụ trả phiếu cho UUID đã gửi. Phiếu có thể mang trạng thái `pending`, `active`, `revoked` hoặc `expired`. Kiểm tra trạng thái ở API bệnh viện để xác nhận phiếu đã được xác minh và áp dụng.

Nếu bước này thành công và domain trả `502`, kiểm tra upstream ngay trên máy cấp phép. Trong cùng cửa sổ, dùng lại `$body` của lệnh trên.

```powershell
Test-NetConnection -ComputerName 127.0.0.1 -Port 5187
$proxyResponse = Invoke-RestMethod -Uri 'http://127.0.0.1:5187/api/licenses/check' `
    -Method Post -ContentType 'application/json' -Body $body -TimeoutSec 10
[bool]$proxyResponse.ticket
```

### 2. Từ máy API bệnh viện, kiểm tra đường đi tới domain cấp phép

```powershell
$licenseBase = 'https://license.example.com'
$installationId = Read-Host 'Nhap UUID da cau hinh tren API benh vien'
$body = @{ installationId = $installationId } | ConvertTo-Json -Compress
Test-NetConnection -ComputerName ([uri]$licenseBase).Host -Port 443
$ticketResponse = Invoke-RestMethod -Uri "$licenseBase/api/licenses/check" `
    -Method Post -ContentType 'application/json' -Body $body -TimeoutSec 10
[bool]$ticketResponse.ticket

foreach ($path in @('/admin', '/api/admin/licenses')) {
    try {
        $response = Invoke-WebRequest -Uri ($licenseBase + $path) -UseBasicParsing -TimeoutSec 10 -ErrorAction Stop
        "${path}: $($response.StatusCode)"
    } catch {
        if ($null -eq $_.Exception.Response) { throw }
        "${path}: $([int]$_.Exception.Response.StatusCode)"
    }
}
```

Kỳ vọng cổng 443 thông, có phiếu và cả hai đường dẫn quản trị trả `404` trên domain. Lệnh POST đồng thời kiểm tra việc bắt tay HTTPS và định tuyến IIS. Với cấu hình chạy chung máy cấp phép và API, dùng bài kiểm tra localhost ở bước 1.

### 3. Kiểm tra API bệnh viện và trình duyệt

Thay địa chỉ `127.0.0.1:8016` bằng binding của API IIS nếu khác. Chạy hai lệnh này trên chính máy API.

```powershell
$apiBase = 'http://127.0.0.1:8016'
Invoke-RestMethod -Uri "$apiBase/api/health/ping" -TimeoutSec 10
Invoke-RestMethod -Uri "$apiBase/api/license/status" -TimeoutSec 10
```

Ping cần trả `success: true` và `data.status: ok`. Sau khi cấp, trạng thái phải là `active` và UUID phải khớp. Từ máy người dùng, kiểm tra theo địa chỉ thật mà trình duyệt đang dùng. Ví dụ, nếu frontend và API dùng chung địa chỉ IIS, thay `$hospitalWebBase` bằng địa chỉ đó, rồi mở **Thiết bị** và xem request `/api/devices` trong tab Network.

```powershell
$hospitalWebBase = 'https://hospital.example.com'
Invoke-RestMethod -Uri "$hospitalWebBase/api/license/status" -TimeoutSec 10
```

### 4. Thử vòng đời trên UUID hoặc bản cài QA

| Thao tác | Kỳ vọng ở `/api/license/status` và giao diện |
| --- | --- |
| Khởi chạy với UUID mới | `pending`. Đăng nhập và nghiệp vụ bị chặn. |
| Cấp thử rồi chờ lần kiểm tra kế tiếp hoặc recycle App Pool | `active`. Đăng nhập và mở được trang Thiết bị. |
| Thu hồi, chờ lần kiểm tra thành công hoặc recycle App Pool | `revoked`. Tải lại trang Thiết bị thấy «Giấy phép đã bị thu hồi. Hãy liên hệ quản trị viên.» Các request nghiệp vụ trả `503`, kể cả phiên đã đăng nhập. |
| Chọn **Gia hạn / mở lại** với hạn trong tương lai, đợi API kiểm tra lại | `active`. Nghiệp vụ hoạt động trở lại. |
| Dùng UUID QA có hạn sắp đến, xác minh đã nhận phiếu còn hạn rồi chờ qua mốc hết hạn | `expired`. Nghiệp vụ bị chặn. Có thể gia hạn lại sau khi kiểm tra. |
| Với phiếu QA `active` vừa xác minh, tạm ngắt riêng đường kết nối từ API QA tới máy cấp phép | API giữ `active` đến mốc sớm hơn giữa hạn giấy phép và 72 giờ tính từ lúc phiếu được phát hành. Hết thời gian dự phòng trước hạn giấy phép thì chuyển `unverified`. Nối lại mạng và đợi lần kiểm tra thành công để áp dụng trạng thái mới. |

Đã kiểm tra trên demo việc cấp thành `active` qua cổng `8017`, và việc thu hồi trả `revoked` đồng thời hiển thị thông báo trên trang Thiết bị.

## Chuyển sang máy chủ cấp phép mới

1. Ghi lại domain đang dùng, `KeyId` và UUID của các bản cài. Chuẩn bị bộ publish, IIS, TLS và tài khoản chạy trên máy mới. Sao lưu có bảo vệ `state.json` và cặp `private.pem`/`public.pem` từ máy cũ.
2. Dừng tác vụ cũ và tiến trình đang chạy trước khi sao chép `state.json` lần cuối. Copy bản trạng thái mới nhất và cặp khóa cũ vào thư mục dữ liệu máy mới. Giữ `KeyId` để API bệnh viện tiếp tục xác minh bằng cùng `public.pem`. Bỏ qua bước `generate-keys`. Cấu hình `AdminKey` và chứng chỉ quản trị localhost cho máy mới.
3. Khởi động máy mới. Kiểm tra `https://localhost:5186/admin`, hồ sơ, hạn và lịch sử. Thử API check bằng UUID QA, kiểm tra IIS bằng domain và xác nhận các đường quản trị trả `404`.
4. Nếu giữ domain, chuyển DNS sang IIS mới và kiểm tra từ chính máy API bệnh viện khi DNS đã cập nhật. Nếu đổi domain, cập nhật `HospitalLicense__CheckUrl` ở từng API bệnh viện và recycle App Pool. Giữ UUID, `KeyId`, `public.pem` và cache hiện có của API bệnh viện.
5. Xác nhận `active` cho bản cài đang có hiệu lực, thử lại một thao tác nghiệp vụ và đối chiếu hạn cùng lần kiểm tra gần nhất trên trang quản trị. Giữ máy cũ dừng. Nếu cần quay lại sau khi đã có cấp, gia hạn hoặc thu hồi trên máy mới, dừng máy mới và đồng bộ bản `state.json` mới nhất về máy cũ trước khi đổi đường dẫn trở lại. Bản trạng thái cũ có thể bị API bệnh viện bỏ qua vì `stateVersion` thấp hơn phiếu đang lưu.

## Xử lý lỗi thường gặp

- **`Unable to connect to the remote server`.** Kiểm tra tiến trình đã chạy và đang nghe trên đúng cổng bằng `Test-NetConnection -ComputerName 127.0.0.1 -Port 8016` cho API dev hoặc `Test-NetConnection -ComputerName localhost -Port 5186` cho quản trị. Với domain, kiểm tra DNS và binding HTTPS theo bài thử cổng 443. URL trong PowerShell dùng `http://` hoặc `https://`.
- **`pending`.** Máy cấp phép đã trả phiếu hợp lệ cho một UUID chờ cấp. Đối chiếu UUID từ `/api/license/status` với hồ sơ đã cấp, rồi chờ hoặc recycle API bệnh viện. Nếu lệnh quản trị trả `401`, nhập lại khóa của tiến trình đang chạy. Nếu `trial` trả `409`, kiểm tra trạng thái trước khi chọn thao tác tiếp theo.
- **PFX báo `The specified network password is not correct`.** Kiểm tra `AdminCertificatePath` và mật khẩu đã dùng khi xuất `.pfx`. Trên máy cấp phép có thể thử đọc chứng chỉ theo lệnh bên dưới. Nếu sai, sửa cấu hình bằng mật khẩu đúng hoặc xuất lại PFX rồi chạy lại dịch vụ.

```powershell
$settings = Import-PowerShellDataFile -LiteralPath 'D:\QLTBYT-License-Data\license-settings.psd1'
$pfxPassword = ConvertTo-SecureString $settings.AdminCertificatePassword -AsPlainText -Force
Get-PfxData -FilePath $settings.AdminCertificatePath -Password $pfxPassword |
    Select-Object -ExpandProperty EndEntityCertificates |
    Select-Object Subject, Thumbprint, NotAfter
Remove-Variable settings, pfxPassword
```

- **`unverified` và log có `HttpRequestException`.** Chạy bài thử POST trên máy API bệnh viện. Nếu dùng HTTPS localhost với chứng chỉ tự ký và PowerShell của người quản trị nhận phiếu nhưng API dưới IIS vẫn lỗi, kiểm tra kho tin cậy Local Machine. Sau khi đối chiếu thumbprint với chứng chỉ đang dùng cho `localhost`, chạy lệnh dưới bằng PowerShell có quyền quản trị nếu kết quả là `False`. Recycle App Pool và thử lại `/api/license/status`. Khi dùng domain, kiểm tra hostname, hạn và chuỗi tin cậy của chứng chỉ domain.

```powershell
$cer = 'D:\QLTBYT-License-Data\localhost.cer'
$cert = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2 -ArgumentList $cer
$cert | Select-Object Subject, Thumbprint, NotAfter
$trustPath = "Cert:\LocalMachine\Root\$($cert.Thumbprint)"
Test-Path $trustPath
# Chỉ chạy dòng import khi đã đối chiếu thumbprint và kho LocalMachine chưa tin cậy chứng chỉ.
Import-Certificate -FilePath $cer -CertStoreLocation 'Cert:\LocalMachine\Root'
Test-Path $trustPath
```

- **Check trả HTTP 200 nhưng vẫn `unverified`.** Kiểm tra cùng UUID, `KeyId` và đúng `public.pem`, quyền truy cập cache và cảnh báo xác minh trong log. Sau khi chuyển server, đối chiếu phiên bản giấy phép để phát hiện `state.json` khôi phục từ bản cũ.
- **IIS trả `503` cả ở ping, Windows log ghi `failed to load coreclr` hoặc `CLR worker thread exited prematurely`.** Xem lỗi đầu tiên trong `stdout` của API. Nếu ghi `HospitalLicense:InstallationId must be a non-empty UUID`, bổ sung UUID đã đăng ký và kiểm tra lại toàn bộ cấu hình `HospitalLicense`. Nếu cần tái hiện ngoài IIS, dùng cùng thư mục publish và cấu hình Production, chạy trên một cổng loopback còn trống rồi dừng bằng Ctrl+C sau khi xem log. Hạn chế bật stdout lâu trên server và giữ thư mục log có phân quyền.

```powershell
Set-Location 'D:\Hoang\qltbyt_v2\backend\qltbyt-api'
Get-ChildItem '.\logs\stdout*.log' |
    Sort-Object LastWriteTime -Descending | Select-Object -First 1 |
    Get-Content -Tail 100

Get-ChildItem '.\logs\qltbyt-*.log' |
    Sort-Object LastWriteTime -Descending | Select-Object -First 1 |
    Select-String -Pattern 'api/licenses/check|Hospital license check failed|hospital license cache' |
    Select-Object -Last 20
```

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Production'
$env:DOTNET_ENVIRONMENT = 'Production'
dotnet .\QLTBYT.API.dll --urls 'http://127.0.0.1:18016'
```

Khi chạy tay, các biến chỉ đặt trong IIS cần được cung cấp cho phiên PowerShell bằng cấu hình tương ứng. Lỗi SQL `Named Pipes Provider, error: 40` cần kiểm tra kết nối tới SQL của API bệnh viện trước. Dùng cả ping và trạng thái license để phân biệt lỗi khởi động API, lỗi license và lỗi kết nối cơ sở dữ liệu nghiệp vụ.
