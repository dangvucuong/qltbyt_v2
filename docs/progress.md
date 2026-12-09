# Progress

## Current goal
- Nối trạng thái giấy phép vào trang đăng nhập React và nghiệm thu demo qua HTTPS.

## In progress
- Trang đăng nhập React đã đọc trạng thái giấy phép. Còn nghiệm thu bản frontend mới qua HTTPS trên demo.

## Next
0. Nghiệm thu phát hành trên bản sao dữ liệu thực, gồm IIS và CA2 RS — `docs/NGHIEP_VU_PHAN_QUYEN.md`.
1. Bật SMTP khi có tài khoản gửi thư — email sự cố đã soạn, hiện `Enabled: false`
2. Deploy: `VITE_API_BASE_URL` để trống, build lại frontend, CORS `https://demo-quanlytbyt.sungroup.com.vn`, IIS chuyển `/api`, `/files`, `/captures`, `/hdbaotri` vào API `127.0.0.1:8016`
3. Đăng nhập AD khi làm sau — `docs/PHUONG_AN_AD.md`
4. Nghiệm thu trang đăng nhập với giấy phép bị chặn và kiểm tra nút thử lại sau khi kích hoạt trên bản QA qua HTTPS.
5. Nhắc hạn kiểm định qua email — triển khai Windows Service riêng, chạy hằng ngày lúc 06:00 giờ Việt Nam và chạy bù nếu lỡ lịch. Chuyển tác vụ nhắc cũ khỏi API khi đưa dịch vụ mới vào chạy.
   - Thêm trường Nhắc trước (ngày) cho từng thiết bị, mặc định 90 ngày nếu bỏ trống. Bỏ qua thiết bị chưa có hạn kiểm định.
   - Gửi SMTP cho admin và kỹ thuật viên phụ trách khoa/phòng. Lưu trạng thái theo thiết bị, kỳ kiểm định và người nhận để tránh gửi lặp, thử lại khi lỗi.
   - Nghiệm thu khi không có phiên đăng nhập, với nhiều mốc nhắc, đúng phạm vi người nhận và chạy lại không gửi trùng.
   - Bước tiếp theo: cài Windows Service ở chế độ DryRun trên server và nghiệm thu SMTP thật. Xem `QLTBYT.Reminders/README.md`.
6. Nghiệm thu ký số phiếu PSC, BCKT và PNT trên CA2 RS với tài khoản thử. Duyệt PIN trên app CA2 RS, mở PDF đã lưu để kiểm tra chữ ký và TSA.

## Decisions
- Quản trị hệ thống có toàn quyền chức năng và gán một vai trò cho mỗi tài khoản — `docs/PHUONG_AN_PHAN_QUYEN_VAI_TRO.md`.
- Nhập Excel thiết bị: đối chiếu khoa/phòng theo tên duy nhất hoặc ID. Mã trùng hoặc dòng sai chặn cả lô, hiển thị dòng lỗi và cách sửa.
- Nhập Excel khoa/phòng và vật tư: rà cả tệp, báo lỗi theo dòng. Tên khoa/phòng hoặc mã vật tư trùng chặn cả lô.
- Hướng dẫn dùng viết cho bác sĩ và nhân viên, bám menu và quyền thật
- AD: chỉ kiểm tra mật khẩu Windows, quyền vẫn trong bảng tài khoản. Chưa code
- Site công khai là `https://demo-quanlytbyt.sungroup.com.vn` (không ghi cổng). API không mở cổng ra internet
- Máy chủ cấp phép ký phiếu RS256. API bệnh viện kiểm tra khi khởi động và mỗi 30 phút ở Production.
- Khi mất kết nối, phiếu có hiệu lực dùng tối đa 72 giờ kể từ lúc phát hành và chỉ đến hạn giấy phép. Khi nhận phiếu thu hồi, API chặn nghiệp vụ ngay.

## Key files
- `qltbyt-frontend/src/pages/LoginPage.tsx` — hiển thị trạng thái giấy phép và cho kiểm tra lại.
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
- Tên miền demo chưa phân giải được từ máy hiện tại khi kiểm tra HTTPS.
- Nhập Excel thiết bị 34 cột, khoa/phòng và vật tư cần triển khai bản API tương ứng.
- Trang quản trị mặc định tắt và chỉ chạy qua HTTPS localhost khi bật.
- Bộ test giấy phép đạt 2/2. Toàn solution đạt 46/61, số test lỗi vẫn là 15 như trước khi tích hợp.
- Kỹ sư khu vực xem báo cáo nhưng không sửa máy, không xử lý sự cố
- Kho TVT chỉ ban lãnh đạo và nhân viên mạng lưới
- Bản `.env.production` hiện vẫn trỏ `http://27.118.16.152:8016` cho đến khi build lại
- Database local `db_QLTBYT` còn 22 thiết bị: 20 máy giữ lại và 2 máy QA. API đang chạy cần khởi động lại mới có bản kiểm kê mới

## Done (recent)
- 2026-12-09 Thêm chọn và bỏ chọn toàn nhóm quyền trên trang vai trò — `RolesPage.tsx`.
- 2026-12-09 Tạo PDF hướng dẫn phân quyền và thêm chương vào HDSD chung — `HUONG_DAN_PHAN_QUYEN.pdf`, `HUONG_DAN_SU_DUNG_TOAN_HE_THONG.pdf`.
- 2026-12-09 Bố trí danh sách và chi tiết vai trò hai cột, thêm chế độ xem — `RolesPage.tsx`, `RolesPage.css`.
- 2026-12-09 Tách danh sách quyền thành từng khung thoáng hơn — `RolesPage.tsx`, `RolesPage.css`.
- 2026-12-09 Tách trang tạo/sửa vai trò và Việt hóa nhãn quyền — `RolesPage.tsx`.
- 2026-12-09 Chạy API và frontend local với cờ phân quyền, xác minh proxy và bảo vệ route — `docs/NGHIEP_VU_PHAN_QUYEN.md`.
- 2026-12-09 Sao lưu, vá schema và nạp vai trò trên CSDL local — `patch_roles_permissions.sql`, `seed_roles_permissions.sql`.
- 2026-12-09 Hoàn thiện API phiên, giao diện quản trị vai trò và tài khoản, bảo vệ tải tệp — `RolesPage.tsx`, `UsersPage.tsx`, `ProtectedFilesMiddleware.cs`.
- 2026-12-09 Viết tài liệu nghiệp vụ và hướng dẫn nghiệm thu — `docs/NGHIEP_VU_PHAN_QUYEN.md`.
- 2026-12-09 Chuyển policy Tổng quan, Thông báo và route nhật ký cũ; kiểm thử phạm vi cache — `DevicePermissionPilotTests.cs`.
- 2026-12-09 Chuyển policy danh mục, cài đặt và nhật ký hệ thống, kiểm thử quyền độc lập — `DevicePermissionPilotTests.cs`.
- 2026-12-09 Chuyển policy hồ sơ pháp lý và ký số, kiểm thử phạm vi và chủ phiên — `DevicePermissionPilotTests.cs`.
- 2026-12-09 Chuyển policy Kho TVT và Gói thầu, kiểm thử nhập/xuất kho và phạm vi thiết bị — `DevicePermissionPilotTests.cs`.
- 2026-12-09 Chuyển policy khoa/phòng và nhân sự, kiểm thử phạm vi qua HTTP — `DevicePermissionPilotTests.cs`.
- 2026-12-09 Chuyển policy kiểm kê và báo cáo, kiểm thử quyền tài chính qua HTTP — `ReportService.Kiemke.cs`, `DevicePermissionPilotTests.cs`.
- 2026-12-09 Nghiệm thu HTTP pilot và chuyển xuất thiết bị, sự kiện, nhật ký — `DevicePermissionPilotTests.cs`, `DeviceAuthorization.cs`.
- 2026-12-09 Ánh xạ policy cho 26 route thiết bị và bổ sung kiểm tra phạm vi khoa — `DeviceAuthorization.cs`, `DeviceAuthorizationTests.cs`.
- 2026-12-09 Thêm API vai trò, gán vai trò và khóa bảo vệ admin cuối — `RolesController.cs`, `UserAccountService.cs`.
- 2026-12-09 Build frontend và nghiệm thu tạo/gán vai trò trên Chrome với API giả lập, kiểm thử backend trên SQL Server — `DevicePermissionPilotTests.cs`.
