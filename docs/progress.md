# Progress

## Current goal
- Thông báo trên giao diện và API dùng tiếng Việt, kể cả khi mất mạng hoặc dữ liệu không đúng định dạng.

## In progress
- Quản trị giấy phép đã mở rộng trên dev. Nối trạng thái vào React và nghiệm thu demo vẫn để sau.

## Next
1. Bật SMTP khi có tài khoản gửi thư — email sự cố đã soạn, hiện `Enabled: false`
2. Deploy: `VITE_API_BASE_URL` để trống, build lại frontend, CORS `https://demo-quanlytbyt.sungroup.com.vn`, IIS chuyển `/api`, `/files`, `/captures`, `/hdbaotri` vào API `127.0.0.1:8016`
3. Đăng nhập AD khi làm sau — `docs/PHUONG_AN_AD.md`
4. Khi tiếp tục phần giấy phép, nối trạng thái vào trang đăng nhập React và nghiệm thu demo qua HTTPS.

## Decisions
- Hướng dẫn dùng viết cho bác sĩ và nhân viên, bám menu và quyền thật
- AD: chỉ kiểm tra mật khẩu Windows, quyền vẫn trong bảng tài khoản. Chưa code
- Site công khai là `https://demo-quanlytbyt.sungroup.com.vn` (không ghi cổng). API không mở cổng ra internet
- Máy chủ cấp phép ký phiếu RS256. API bệnh viện kiểm tra khi khởi động và mỗi 30 phút ở Production.
- Khi mất kết nối, phiếu có hiệu lực dùng tối đa 72 giờ kể từ lúc phát hành và chỉ đến hạn giấy phép. Khi nhận phiếu thu hồi, API chặn nghiệp vụ ngay.

## Key files
- `docs/HUONG_DAN_SU_DUNG.md` — hướng dẫn người dùng cuối
- `docs/TAI_KHOAN_VA_QUYEN.md` — tài khoản test và quyền từng nhóm
- `docs/PHUONG_AN_AD.md` — phương án AD, chưa triển khai
- `docs/PHUONG_AN_LICENSE_TU_XA.md` — hợp đồng phiếu ký và hướng dẫn chạy dev.
- `QLTBYT.License/Program.cs` — dịch vụ cấp phép và API quản trị.
- `QLTBYT.License/Admin.html` — giao diện quản trị dev qua HTTPS localhost.
- `QLTBYT.API/Services/HospitalLicense.cs` — xác minh, kiểm tra định kỳ và lưu phiếu.
- `QLTBYT.API.Tests/Step0/HospitalLicenseTests.cs` — kiểm thử tích hợp giấy phép.
- `scripts/db_QLTBYT.sql` — schema database đang chạy trên máy này

## Known issues / constraints
- Trang quản trị mặc định tắt và chỉ chạy qua HTTPS localhost khi bật.
- Bộ test giấy phép đạt 2/2. Toàn solution đạt 46/61, số test lỗi vẫn là 15 như trước khi tích hợp.
- Kỹ sư khu vực xem báo cáo nhưng không sửa máy, không xử lý sự cố
- Kho TVT chỉ ban lãnh đạo và nhân viên mạng lưới
- Bản `.env.production` hiện vẫn trỏ `http://27.118.16.152:8016` cho đến khi build lại
- Database local `db_QLTBYT` còn 22 thiết bị: 20 máy giữ lại và 2 máy QA. API đang chạy cần khởi động lại mới có bản kiểm kê mới

## Done (recent)
- 2026-12-01 Thông báo tiếng Việt: mất mạng, lỗi ngày, nhập Excel, tải tệp, nhãn kho, lỗi giấy phép
- 2026-12-01 Nhật ký hệ thống: lọc theo ngày lịch YYYY-MM-DD, cả hai mốc đều lấy đầu ngày
- 2026-12-01 Chuông thông báo: nhãn Chưa xem/Đã xem. «Xem tất cả» tắt badge
- 2026-12-01 Nhân sự: bỏ chọn đơn vị được lưu. Nhân sự và đơn vị từ chối email sai định dạng
- 2026-12-01 Hồ sơ pháp lý: User không còn xem danh sách; form trống bị từ chối
- 2026-12-01 Gói thầu: từ chối mã trùng; danh sách thiết bị của gói trả thêm đơn vị sử dụng
- 2026-12-01 Nhật ký sử dụng: từ chối khi trống cả Số giờ và Số ca; cập nhật một trường thì giữ trường còn lại
- 2026-12-01 Kiểm kê: Excel của User bỏ nguyên giá và khấu hao. Giá cao nhất bằng 0 chỉ giữ máy có nguyên giá không quá 0
- 2026-12-01 Xử lý sự cố giữ mô tả gốc, nội dung xử lý lưu riêng. Chuyển giao ghi nhận là đã xong, không còn dòng chờ xử lý
- 2026-12-01 Xóa dữ liệu thừa ngoài 20 thiết bị: 3 máy demo, 2 sự cố, 29 hồ sơ pháp lý không gắn máy, 3 file và 3 mã QR
- 2026-12-01 Quét QR và ô tìm thiết bị khớp đúng nội dung QR/NFC đã lưu ở QuanlyMa
- 2026-12-01 Thêm hồ sơ và danh sách bệnh viện, tìm kiếm, lọc, loại giấy phép, ngày cấp và lịch sử thay đổi. Đã kiểm tra đọc tệp giấy phép cũ qua HTTPS.