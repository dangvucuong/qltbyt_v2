# Progress

## Current goal
- Không

## In progress
- Không

## Next
1. Giấy phép kiểm tra từ xa — `docs/PHUONG_AN_LICENSE_TU_XA.md`. Máy chủ mình ký phiếu, API bệnh viện gọi mỗi 30 phút, mất mạng được 72 giờ
2. Bật SMTP khi có tài khoản gửi thư — email sự cố đã soạn, hiện `Enabled: false`
3. Deploy: `VITE_API_BASE_URL` để trống, build lại frontend, CORS `https://demo-quanlytbyt.sungroup.com.vn`, IIS chuyển `/api`, `/files`, `/captures`, `/hdbaotri` vào API `127.0.0.1:8016`
4. Đăng nhập AD khi làm sau — `docs/PHUONG_AN_AD.md`

## Decisions
- Hướng dẫn dùng viết cho bác sĩ và nhân viên, bám menu và quyền thật
- AD: chỉ kiểm tra mật khẩu Windows, quyền vẫn trong bảng tài khoản. Chưa code
- Site công khai là `https://demo-quanlytbyt.sungroup.com.vn` (không ghi cổng). API không mở cổng ra internet
- Giấy phép offline đã gỡ. Kiểm soát bằng máy chủ của mình, chưa code

## Key files
- `docs/HUONG_DAN_SU_DUNG.md` — hướng dẫn người dùng cuối
- `docs/TAI_KHOAN_VA_QUYEN.md` — tài khoản test và quyền từng nhóm
- `docs/PHUONG_AN_AD.md` — phương án AD, chưa triển khai
- `docs/PHUONG_AN_LICENSE_TU_XA.md` — phương án giấy phép từ xa, làm tiếp
- `scripts/db_QLTBYT.sql` — schema database đang chạy trên máy này

## Known issues / constraints
- Kỹ sư khu vực xem báo cáo nhưng không sửa máy, không xử lý sự cố
- Kho TVT chỉ ban lãnh đạo và nhân viên mạng lưới
- Bản `.env.production` hiện vẫn trỏ `http://27.118.16.152:8016` cho đến khi build lại

## Done (recent)
- 2026-12-01 Gỡ giấy phép offline, ghi phương án kiểm tra từ xa
- 2026-11-30 Đẩy `master` lên github.com/dangvucuong/qltbyt_v2, commit 1039888
- 2026-11-30 Email sự cố gửi cho LoaiTK dưới 3 hoặc người quản lý máy; nội dung đủ tên, serial, khoa, người làm. SMTP vẫn tắt
- 2026-11-30 BCKT và PNT in PDF trên trang phiếu; PNT để mục xử lý trống, loại xử lý cố định "Đã xử lý"
- 2026-11-30 Lọc sự cố theo mã, tên, loại, nội dung, thời gian, trạng thái; nút lọc thẳng hàng ô nhập
- 2026-11-30 Nút Xử lý sự cố trên chi tiết thiết bị, cùng hộp thoại với danh sách sự cố
- 2026-11-30 Chốt deploy cùng domain, API nội bộ, không mở cổng backend
- 2026-11-30 Ghi phương án đăng nhập AD, chưa sửa code
- 2026-11-30 Tách màu biểu đồ Tổng quan, giữ hai biểu đồ cạnh nhau
