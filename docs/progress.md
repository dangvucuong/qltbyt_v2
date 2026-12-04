# Progress

## Current goal
- Nối trạng thái giấy phép vào trang đăng nhập React và nghiệm thu demo qua HTTPS.

## In progress
- Quản trị giấy phép đã mở rộng trên dev. Nối trạng thái vào React và nghiệm thu demo vẫn để sau.

## Next
1. Bật SMTP khi có tài khoản gửi thư — email sự cố đã soạn, hiện `Enabled: false`
2. Deploy: `VITE_API_BASE_URL` để trống, build lại frontend, CORS `https://demo-quanlytbyt.sungroup.com.vn`, IIS chuyển `/api`, `/files`, `/captures`, `/hdbaotri` vào API `127.0.0.1:8016`
3. Đăng nhập AD khi làm sau — `docs/PHUONG_AN_AD.md`
4. Khi tiếp tục phần giấy phép, nối trạng thái vào trang đăng nhập React và nghiệm thu demo qua HTTPS.
5. Nhắc hạn kiểm định qua email — triển khai Windows Service riêng, chạy hằng ngày lúc 06:00 giờ Việt Nam và chạy bù nếu lỡ lịch. Chuyển tác vụ nhắc cũ khỏi API khi đưa dịch vụ mới vào chạy.
   - Thêm trường Nhắc trước (ngày) cho từng thiết bị, mặc định 90 ngày nếu bỏ trống. Bỏ qua thiết bị chưa có hạn kiểm định.
   - Gửi SMTP cho admin và kỹ thuật viên phụ trách khoa/phòng. Lưu trạng thái theo thiết bị, kỳ kiểm định và người nhận để tránh gửi lặp, thử lại khi lỗi.
   - Nghiệm thu khi không có phiên đăng nhập, với nhiều mốc nhắc, đúng phạm vi người nhận và chạy lại không gửi trùng.
   - Bước tiếp theo: cài Windows Service ở chế độ DryRun trên server và nghiệm thu SMTP thật. Xem `QLTBYT.Reminders/README.md`.
6. Nghiệm thu ký số phiếu PSC, BCKT và PNT trên CA2 RS với tài khoản thử. Duyệt PIN trên app CA2 RS, mở PDF đã lưu để kiểm tra chữ ký và TSA.

## Decisions
- Nhập Excel thiết bị: đối chiếu khoa/phòng theo tên duy nhất hoặc ID. Mã trùng hoặc dòng sai chặn cả lô, hiển thị dòng lỗi và cách sửa.
- Nhập Excel khoa/phòng và vật tư: rà cả tệp, báo lỗi theo dòng. Tên khoa/phòng hoặc mã vật tư trùng chặn cả lô.
- Hướng dẫn dùng viết cho bác sĩ và nhân viên, bám menu và quyền thật
- AD: chỉ kiểm tra mật khẩu Windows, quyền vẫn trong bảng tài khoản. Chưa code
- Site công khai là `https://demo-quanlytbyt.sungroup.com.vn` (không ghi cổng). API không mở cổng ra internet
- Máy chủ cấp phép ký phiếu RS256. API bệnh viện kiểm tra khi khởi động và mỗi 30 phút ở Production.
- Khi mất kết nối, phiếu có hiệu lực dùng tối đa 72 giờ kể từ lúc phát hành và chỉ đến hạn giấy phép. Khi nhận phiếu thu hồi, API chặn nghiệp vụ ngay.

## Key files
- `QLTBYT.API/Services/DeviceService.Excel.cs` — đọc và kiểm tra dữ liệu thiết bị trước khi lưu.
- `docs/excel-templates/Mau_Import_Danh_sach_thiet_bi.xlsx` — mẫu 34 cột có dòng minh họa.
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
- Nhập Excel thiết bị 34 cột, khoa/phòng và vật tư cần triển khai bản API tương ứng.
- Trang quản trị mặc định tắt và chỉ chạy qua HTTPS localhost khi bật.
- Bộ test giấy phép đạt 2/2. Toàn solution đạt 46/61, số test lỗi vẫn là 15 như trước khi tích hợp.
- Kỹ sư khu vực xem báo cáo nhưng không sửa máy, không xử lý sự cố
- Kho TVT chỉ ban lãnh đạo và nhân viên mạng lưới
- Bản `.env.production` hiện vẫn trỏ `http://27.118.16.152:8016` cho đến khi build lại
- Database local `db_QLTBYT` còn 22 thiết bị: 20 máy giữ lại và 2 máy QA. API đang chạy cần khởi động lại mới có bản kiểm kê mới

## Done (recent)
- 2026-12-04 Thêm chức năng tự lưu User ID CA2 RS và serial chứng thư tại trang Tài khoản cá nhân.
- 2026-12-04 Thêm `docs/HUONG_DAN_KY_SO.pdf` và cập nhật chương ký số trong `docs/HUONG_DAN_SU_DUNG_TOAN_HE_THONG.pdf`.
- 2026-12-04 Quản trị tài khoản lưu User ID CA2 RS và serial chứng thư. Phiên ký dùng thông tin của tài khoản đăng nhập. Đã áp dụng `scripts/patch_user_signing_profile.sql` trên dev và chuyển cấu hình thử vào tài khoản admin local.
- 2026-12-04 Hiển thị tên file trong Tài liệu thiết bị và nối nút Ký số PDF với luồng khoanh vùng, duyệt PIN CA2 RS và lưu bản ký mới. Người dùng xác nhận mở được PDF từ tab Tài liệu sau khi cập nhật backend.
- 2026-12-04 Nhúng font Unicode cho chữ ký PDF. Lần tra cứu kết quả đầu sau 1,5 giây, các lần sau đợi 3 giây kể từ khi nhận phản hồi.
- 2026-12-04 Người dùng xác nhận ký CA2 RS thành công. Thêm loading khi chờ và tự hiển thị PDF đã ký trong trang xem phiếu.
- 2026-12-04 Sửa gọi CA2 RS bằng JSON có Content-Length và hiển thị lỗi ký theo từng bước. Đã đối chiếu get_certificate trả HTTP 200 với Content-Length.
- 2026-12-04 Bỏ tự chạy tác vụ tạo tài khoản và dữ liệu mẫu khi khởi động API dev.
- 2026-12-04 Nối xem phiếu, khoanh vùng, gọi ký CA2 RS và lưu PDF có TSA. Kiểm thử API giả lập và xác minh PDF với chứng thư thử. Phiên phase test lưu trong bộ nhớ, cấu hình tài khoản ký thử chỉ đặt ở dev.
- Hoàn tất bước 4 cho email nhắc kiểm định. Worker độc lập đã chạy qua SQL QA và SMTP giả lập, xác nhận phạm vi người nhận và không gửi lặp khi chạy lại. Thêm nút Sửa thiết bị trên trang chi tiết.
- Hoàn tất bước 3 cho email nhắc kiểm định. Hồ sơ thiết bị cho đặt số ngày nhắc và hiển thị giá trị áp dụng. Kiểm thử API trên SQL QA với giá trị 0, 30, để trống và số âm.
- Hoàn tất bước 2 cho email nhắc kiểm định. Kiểm thử và áp dụng `scripts/patch_inspection_reminders.sql` vào SQL local. Trường trống dùng mặc định 90 ngày, giá trị 0 nhắc đúng ngày, bảng gửi chặn trùng theo thiết bị, kỳ và người nhận.
- 2026-12-03 Hoàn tất nút mở/tắt camera và bộ đọc QR dự phòng. Người dùng đã xác nhận quét thành công trên điện thoại.
