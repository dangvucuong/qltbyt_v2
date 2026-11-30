# Phương án giấy phép kiểm tra từ xa

**Trạng thái:** chưa làm. Đã gỡ bản giấy phép ký offline (dán giấy trên máy bệnh viện).  
**Làm tiếp:** dựng máy chủ giấy phép của mình, API bệnh viện chỉ nhận phiếu đã ký.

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
