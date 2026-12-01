# Phương án giấy phép kiểm tra từ xa

**Trạng thái:** đã có dịch vụ cấp phép độc lập trong `QLTBYT.License` và bộ kiểm tra trong API bệnh viện.

**Làm tiếp:** nối trạng thái giấy phép vào trang đăng nhập và nghiệm thu trên demo qua HTTPS.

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

```powershell
$licenseDevDir = Join-Path ([System.IO.Path]::GetTempPath()) ("qltbyt-license-" + [guid]::NewGuid())
dotnet run --project QLTBYT.License -- generate-keys $licenseDevDir
$env:License__PrivateKeyPath = Join-Path $licenseDevDir 'private.pem'
$env:License__StatePath = Join-Path $licenseDevDir 'state.json'
$env:License__KeyId = 'dev-1'
$env:License__AdminKey = [guid]::NewGuid().ToString('N') + [guid]::NewGuid().ToString('N')
dotnet run --project QLTBYT.License -- --urls http://127.0.0.1:5186
```

API quản trị yêu cầu `Authorization: Bearer <License__AdminKey>`. Dùng `GET /api/admin/licenses/{installationId}` để xem trạng thái và lần kiểm tra cuối. Dùng `POST /api/admin/licenses/{installationId}/{action}` với `trial`, `issue`, `renew` hoặc `revoke`. `issue` và `renew` cần JSON chứa `expiresAtUtc`. `trial` cấp 6 tháng cho mã mới. `renew` có thể mở lại mã đã thu hồi. Lần kiểm tra của mã đã cấp được lưu vào tệp trạng thái.

Bản tối thiểu dùng một tiến trình với tệp trạng thái cục bộ. Khi đưa lên máy chủ, dùng HTTPS, lưu tệp trạng thái ở thư mục bền vững và giới hạn quyền đọc khóa riêng cho tài khoản dịch vụ. Giữ khóa và dữ liệu ngoài Git.

### Giao diện quản trị trên máy dev

Giữ nguyên khóa và tệp trạng thái đang dùng. Sau khi dừng dịch vụ cấp phép bằng Ctrl+C, chạy trong cùng cửa sổ:

```powershell
$env:License__EnableLocalAdmin = 'true'
dotnet run --project QLTBYT.License --no-launch-profile -- --urls 'https://localhost:5186'
```

Mở [trang quản lý](https://localhost:5186/admin) và đăng nhập bằng giá trị `License__AdminKey`. Danh sách tìm được theo tên, mã bệnh viện hoặc UUID cài đặt và lọc được theo trạng thái. Để thêm hồ sơ, tra cứu UUID, nhập tên và mã bệnh viện rồi bấm **Lưu hồ sơ bệnh viện**. Trang chi tiết hiển thị loại giấy phép, ngày cấp, hạn, lần kiểm tra gần nhất và lịch sử cập nhật. Lịch sử được ghi từ khi dùng bản này. Bản ghi cũ giữ nguyên UUID và hạn. Trường loại và ngày cấp cũ chưa có dữ liệu sẽ để trống.

Trang quản trị chỉ phục vụ qua HTTPS trên localhost và mặc định tắt. API bệnh viện nhận thay đổi ở lần kiểm tra kế tiếp hoặc khi khởi động lại.

## Cấu hình API bệnh viện

Trong môi trường `Production`, cấu hình năm biến môi trường sau trước khi khởi động API:

| Biến | Giá trị |
| --- | --- |
| `HospitalLicense__InstallationId` | UUID cố định đã cấp cho bệnh viện. Giữ lại khi nâng cấp. |
| `HospitalLicense__CheckUrl` | URL HTTPS đầy đủ của `/api/licenses/check`. |
| `HospitalLicense__KeyId` | Giá trị `kid` của khóa ký tại máy chủ cấp phép. |
| `HospitalLicense__PublicKeyPath` | Đường dẫn tuyệt đối tới khóa công khai PEM. |
| `HospitalLicense__CachePath` | Đường dẫn tuyệt đối tới tệp cache riêng của API, ngoài các thư mục phục vụ tệp tĩnh. Tài khoản dịch vụ cần quyền ghi. |

API kiểm tra ngay khi khởi động và định kỳ 30 phút, với timeout 10 giây. `GET /api/license/status` trả `{ status, installationId }`. Khi giấy phép không cho phép truy cập, API nghiệp vụ, đăng nhập và tệp tĩnh do API phục vụ trả `503` cùng dữ liệu này. Endpoint ping vẫn phục vụ giám sát. Các trạng thái hiển thị gồm `active`, `pending`, `expired`, `revoked` và `unverified`.

## Vì sao không dùng bản offline

Giấy phép nằm trên máy bệnh viện thì người giữ SQL, file cấu hình và Windows vẫn tắt hoặc kéo dài được. Sửa chuỗi đã ký thì hỏng chữ ký, nhưng xóa mốc giờ rồi chỉnh lùi đồng hồ, đặt `License:Enforced` thành false, hoặc thay khóa công khai vẫn qua được.

Muốn kiểm soát thì quyết định còn hạn hay thu hồi phải nằm trên máy chủ của mình.

## Cách vận hành

Máy bệnh viện định kỳ gọi một địa chỉ HTTPS của mình, gửi mã cài đặt. Máy chủ mình trả một phiếu đã ký: còn hiệu lực, hết hạn, hoặc thu hồi, kèm giờ máy chủ mình và ngày hết hạn.

API bệnh viện kiểm tra chữ ký bằng khóa công khai nhúng trong bản cài. Sửa ngày trong SQL, tự dựng máy chủ giả, hoặc sửa file cấu hình không tạo được phiếu hợp lệ.

Một phiếu cho cả bệnh viện. Mọi người dùng chung một kết quả. Không ai dán giấy phép.

Thu hồi hoặc gia hạn trên máy chủ mình. Lần kiểm tra sau, mọi người bị khóa hoặc được mở, trong khoảng 30 phút nếu máy bệnh viện còn gọi ra được.

## Máy bệnh viện cần có

- API chạy môi trường Production. Bản Production luôn kiểm tra. Không có công tắc tắt trong file cấu hình.
- Cổng ra HTTPS 443 tới đúng một địa chỉ của mình, ví dụ `https://license.dvctechflow.com`. Chỉ máy chủ API cần gọi ra.
- Khóa công khai đi cùng bản cài. Khóa riêng chỉ ở máy chủ giấy phép.

Nếu bệnh viện chặn đường ra đó, phần mềm dùng phiếu hợp lệ cuối cùng tối đa **72 giờ**, rồi khóa. Khoảng này để mạng đứt cuối tuần không dừng bệnh viện ngay. Giờ trên phiếu là giờ máy chủ mình, nên chỉnh lùi đồng hồ bệnh viện không kéo dài khoảng này.

## Việc mình kiểm soát

Mỗi bệnh viện một dòng theo mã cài đặt:

- Bật dùng thử 6 tháng, tính từ lúc bật
- Gia hạn hoặc chuyển bản chính thức
- Thu hồi ngay
- Xem lần cuối máy bệnh viện gọi về

Người quản trị bệnh viện vẫn có thể sửa chương trình để bỏ đoạn gọi về. Việc đó khác với sửa một cột SQL.

## Việc cần làm

1. Dựng API giấy phép nhỏ trên máy chủ mình giữ, tách khỏi máy bệnh viện. Tạo cặp khóa mới. Khóa riêng không rời máy này.
2. Hai lối: bệnh viện gọi kiểm tra; mình gọi cấp, gia hạn, thu hồi. Lối của mình cần khóa quản trị.
3. Sửa API bệnh viện: lúc khởi động, rồi mỗi 30 phút, gọi về và lưu phiếu đã ký. Hết hạn hoặc bị thu hồi thì khóa ngay. Mất mạng thì dùng phiếu cuối, tối đa 72 giờ.
4. Trang đăng nhập khi chưa được cấp hiện mã cài đặt và dòng «Đang chờ cấp phép». Bật mã đó trên máy chủ mình là họ đăng nhập được.
5. Máy lập trình không kiểm tra, để viết code không phụ thuộc máy chủ giấy phép.

## Đã gỡ

Code, khóa, công cụ cấp giấy và bảng `AppLicense` của bản offline. Không còn đường dán giấy phép.
