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

## Decisions
- Nhập Excel thiết bị: đối chiếu khoa/phòng sử dụng theo tên duy nhất hoặc ID trong danh mục. Kiểm tra trước khi lưu cả lô, gặp lỗi đầu tiên thì báo vị trí và không lưu dòng nào. Mã thiết bị đã có hoặc lặp trong file được bỏ qua.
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
- Nhập đủ 34 cột cần triển khai bản API mới. Khoa phòng và vật tư hiện có mẫu thu thập dữ liệu, chưa hỗ trợ nhập Excel hàng loạt.
- Trang quản trị mặc định tắt và chỉ chạy qua HTTPS localhost khi bật.
- Bộ test giấy phép đạt 2/2. Toàn solution đạt 46/61, số test lỗi vẫn là 15 như trước khi tích hợp.
- Kỹ sư khu vực xem báo cáo nhưng không sửa máy, không xử lý sự cố
- Kho TVT chỉ ban lãnh đạo và nhân viên mạng lưới
- Bản `.env.production` hiện vẫn trỏ `http://27.118.16.152:8016` cho đến khi build lại
- Database local `db_QLTBYT` còn 22 thiết bị: 20 máy giữ lại và 2 máy QA. API đang chạy cần khởi động lại mới có bản kiểm kê mới

## Done (recent)
- 2026-12-02 Hoàn tất mẫu Excel thiết bị 34 cột và kiểm thử API trên SQL QA. Đọc lại khớp khoa phòng và các trường mẫu, file sai khoa phòng hoặc ngày không lưu dở dang, nhập lại file không tạo bản ghi trùng.
- 2026-12-02 Tạo mẫu thu thập danh sách khoa phòng và vật tư trong `docs/excel-templates/`.
- 2026-12-02 Ghi quy trình triển khai, chuyển server và kiểm tra bằng PowerShell ở `docs/PHUONG_AN_LICENSE_TU_XA.md`. Demo đã xác nhận `active` và `revoked`.
- 2026-12-01 Đóng gói dịch vụ license .NET 10 tự chứa cho Windows x64, quản trị qua Remote Desktop và kiểm tra phiếu ký trên bản publish.
- 2026-12-01 Thống nhất màu, cỡ chữ và nhãn trạng thái, kiểm tra Tổng quan, Hồ sơ thiết bị và Sự cố trên máy tính và điện thoại.
- 2026-12-01 Đồng nhất thông báo lỗi tiếng Việt, bổ sung nút thử tải lại và giữ nội dung báo sự cố khi gửi lỗi.
- 2026-12-01 Cập nhật kiểm kê, hồ sơ pháp lý và Kho TVT. Tệp Excel dùng bộ lọc đã áp dụng, hồ sơ hiển thị hạn giấy phép, phiếu xuất hiển thị tồn dự kiến.
- 2026-12-01 Cập nhật Tổng quan theo vai trò, mở trực tiếp hàng đợi sự cố và danh sách thiết bị đến hạn kiểm định.
- 2026-12-01 Làm giao diện thử cho danh sách và hồ sơ thiết bị, giữ bộ lọc khi quay lại và mở nhanh hàng đợi sự cố.
- 2026-12-01 Đẩy `master` lên GitHub, commit `3724f4f`. Không đưa khóa quản trị và bản xuất hội thoại
- 2026-12-01 Thông báo tiếng Việt: mất mạng, lỗi ngày, nhập Excel, tải tệp, nhãn kho, lỗi giấy phép
- 2026-12-01 Nhật ký hệ thống: lọc theo ngày lịch YYYY-MM-DD, cả hai mốc đều lấy đầu ngày
