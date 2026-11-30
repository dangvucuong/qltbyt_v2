# Tài khoản đăng nhập và quyền sử dụng

Đối chiếu lúc kiểm tra cơ sở dữ liệu `db_QLTBYT` (bảng tài khoản đang có). Dùng file này để đăng nhập thử từng nhóm.

Mật khẩu trong database đang được mã hóa, không đọc ngược lại được. Chỉ ba tài khoản mẫu do phần mềm tạo (`admin`, `kythuat`, `user`) có mật khẩu đã biết.

---

## 1. Tài khoản để test

Mỗi lần chạy API ở chế độ Development, phần mềm **đặt lại** mật khẩu của `admin`, `kythuat` và `user` thành `Sample@123`. Đổi mật khẩu ba tài khoản này rồi khởi động lại API Development thì mật khẩu sẽ về lại `Sample@123`.

| Tài khoản | Mật khẩu | Nhóm | Dùng để test | Khoa được gán |
|---|---|---|---|---|
| `admin` | `Sample@123` | Ban lãnh đạo | Đủ mọi menu, kể cả Tài khoản, Danh mục, Đơn vị | Ngoại tuyến giáp — nhóm này vẫn xem mọi khoa |
| `kythuat` | `Sample@123` | Tổ kho, thiết bị | Sửa máy, xử lý sự cố, in phiếu, báo cáo, gói thầu, hồ sơ, nhân sự | Không gán khoa — xem mọi máy |
| `user` | `Sample@123` | Nhân viên mạng lưới | Xem máy một khoa, báo hỏng, kiểm kê, kho vật tư | Nội huyết học, hạch |
| `h3` | Không đọc được | Kỹ sư khu vực | Xem báo cáo nhưng không sửa máy, không xử lý sự cố | Đơn vị thử nghiệm lâm sàng |

Ba tài khoản `admin` / `kythuat` / `user` phủ ba nhóm. Nhóm **Kỹ sư khu vực** chỉ có `h3`, và mật khẩu đã mã hóa. Muốn test nhóm này: đăng nhập `admin`, vào **Tài khoản**, sửa `h3`, nhập mật khẩu mới rồi lưu.

Các tài khoản còn lại cũng đã mã hóa mật khẩu. Không dùng được cho đến khi đặt lại mật khẩu bằng `admin`.

| Tài khoản | Họ tên trên hệ thống | Nhóm | Khoa được gán |
|---|---|---|---|
| `h1` | Ban Lãnh Đạo | Ban lãnh đạo | Nội huyết học, hạch |
| `h2` | Tổ Kho | Tổ kho, thiết bị | BQL dự án HCM |
| `h4` | Vận Hành Máy Xạ | Nhân viên mạng lưới | Đơn vị thử nghiệm lâm sàng |
| `h41` | CNTT | Nhân viên mạng lưới | Ngoại phụ khoa |
| `h42` | Trần Thị Máy Thở | Nhân viên mạng lưới | Dinh dưỡng - tiết chế; Ngoại tuyến vú; BQL dự án HCM |
| `h43` | Gu Gu Ma Rông | Nhân viên mạng lưới | Chăm sóc giảm nhẹ |
| `h44` | Đặng Vũ Hoàng | Nhân viên mạng lưới | Nội tuyến vú, tiêu hóa, gan, niệu |
| `dvhoang` | Hoang Admin | Nhân viên mạng lưới | Nội huyết học, hạch |

`dvhoang` mang tên Admin nhưng loại tài khoản là **nhân viên mạng lưới**, nên menu giống `user`, không phải ban lãnh đạo.

Sau khi được đổi loại tài khoản hoặc đổi khoa, phải **đăng xuất rồi đăng nhập lại**.

---

## 2. Bốn nhóm tài khoản

| Nhóm | Ai dùng | Thấy dữ liệu máy nào |
|---|---|---|
| Ban lãnh đạo | Giám đốc, phòng kế hoạch | Mọi khoa |
| Tổ kho, thiết bị | Tổ quản lý trang thiết bị | Mọi khoa |
| Kỹ sư khu vực | Kỹ sư phụ trách một khu | Chỉ các khoa được gán trong tài khoản |
| Nhân viên mạng lưới | Bác sĩ, điều dưỡng, nhân viên khoa | Chỉ các khoa được gán trong tài khoản |

Khoa được gán nằm ở cột khoa/phòng khi sửa tài khoản. Một người có thể gắn nhiều khoa (ví dụ `h42`).

---

## 3. Menu mỗi nhóm nhìn thấy

Có = thấy mục trên cột trái. Không = mục bị ẩn.

| Menu | Ban lãnh đạo | Tổ kho, thiết bị | Kỹ sư khu vực | Nhân viên khoa |
|---|---|---|---|---|
| Tổng quan | Có | Có | Có | Có |
| Sự cố / yêu cầu | Có | Có | Có | Có |
| Thiết bị | Có | Có | Có | Có |
| Quét QR | Có | Có | Có | Có |
| Kiểm kê tài sản | Có | Có | Có | Có |
| Nhật ký sử dụng | Có | Có | Có | Có |
| Báo cáo / số liệu | Có | Có | Có | Không |
| Gói thầu | Có | Có | Không | Không |
| Hồ sơ pháp lý | Có | Có | Không | Không |
| Ký số PDF | Có | Có | Không | Không |
| Nhân sự | Có | Có | Không | Không |
| Kho TVT | Có | Không | Không | Có |
| Đơn vị | Có | Không | Không | Không |
| Danh mục | Có | Không | Không | Không |
| Nhật ký hệ thống | Có | Không | Không | Không |
| Tài khoản | Có | Không | Không | Không |
| Chuông thông báo, đổi mật khẩu | Có | Có | Có | Có |

Điểm dễ nhầm khi test:

- **Tổ kho không vào Kho TVT.** Kho vật tư dành cho ban lãnh đạo và nhân viên khoa. Dùng `admin` hoặc `user` để test kho, không dùng `kythuat`.
- **Kỹ sư khu vực có Báo cáo** nhưng không có Gói thầu, Hồ sơ, Nhân sự, Kho.
- **Nhân viên khoa có Kho TVT** nhưng không có Báo cáo.

---

## 4. Việc làm được trong từng chức năng

### Mọi nhóm đều làm được

- Đăng nhập, đăng xuất, đổi mật khẩu của chính mình.
- Xem tổng quan trong phạm vi khoa mình được xem.
- Tìm và mở hồ sơ máy trong phạm vi đó.
- **Báo sự cố** trên hồ sơ máy (báo hỏng, kiểm tra, yêu cầu khác), kèm ảnh.
- Quét QR hoặc gõ mã tem để mở máy.
- Xem kiểm kê và xuất Excel kiểm kê.
- Xem nhật ký sử dụng.
- Đọc thông báo, đánh dấu đã đọc.

### Chỉ ban lãnh đạo và tổ kho

Dùng `admin` hoặc `kythuat`.

- Thêm máy, sửa máy, nhập nhiều máy từ Excel.
- Chuyển máy sang khoa khác.
- In phiếu tình trạng, bàn giao, nghiệm thu.
- Tải hợp đồng bảo trì, tài liệu, ảnh máy, vật tư đi kèm, thiết bị con, mã QR.
- Ký số file PDF trong thẻ Tài liệu của máy.
- Xử lý sự cố (ghi nội dung, chi phí, file báo cáo) và thêm từ khóa sự cố.
- Ghi nhật ký sử dụng (số giờ, số ca).
- Thêm, sửa hồ sơ pháp lý và tải file giấy tờ.
- Xem và sửa nhân sự.
- Xem danh sách gói thầu và máy trong gói.

### Chỉ ban lãnh đạo

Dùng `admin`. `kythuat` không thấy các nút này.

- Thêm, sửa, xóa gói thầu.
- Xóa hồ sơ pháp lý.
- Thêm, sửa, xóa khoa/phòng.
- Thêm, sửa, xóa danh mục (loại máy, trạng thái, từ khóa, loại hồ sơ…).
- Tạo, sửa, xóa tài khoản và đặt lại mật khẩu người khác.
- Xem nhật ký hệ thống.

### Kỹ sư khu vực

Dùng `h3` sau khi đã đặt mật khẩu.

- Làm được các việc ở mục “mọi nhóm”, trong đúng khoa được gán.
- Vào **Báo cáo / số liệu** và xuất Excel báo cáo.
- Kiểm kê có bộ lọc đầy đủ chỉ khi là ban lãnh đạo hoặc tổ kho. Kỹ sư khu vực chỉ chọn khoa rồi xem bảng.
- Không sửa máy, không in phiếu, không chuyển giao, không xử lý sự cố, không ghi nhật ký.

### Nhân viên khoa

Dùng `user` (khoa Nội huyết học, hạch).

- Làm được các việc ở mục “mọi nhóm”, trong đúng khoa được gán.
- Vào **Kho TVT**: xem tồn, thêm hàng, nhập kho, xuất kho, thêm lô.
- Kiểm kê: chọn khoa được phép, xem bảng, xuất Excel.
- Không vào Báo cáo / số liệu. Nút **Xuất Excel** ở trang Sự cố gọi báo cáo nên tài khoản này không xuất được file đó.

---

## 5. Gợi ý lần test

1. `admin` / `Sample@123` — thấy đủ menu bên trái, mở được **Tài khoản** và **Kho TVT**, sửa được một máy.
2. Đăng xuất. `kythuat` / `Sample@123` — sửa máy và xử lý sự cố được, **không** thấy Kho TVT, Đơn vị, Tài khoản. Vào Gói thầu thì xem được, không có nút Thêm gói thầu.
3. Đăng xuất. `user` / `Sample@123` — danh sách máy chỉ còn khoa Nội huyết học, hạch. Có **Kho TVT**. Không có Báo cáo, không có nút Chỉnh sửa trên hồ sơ máy. Vẫn bấm được **Báo sự cố**.
4. Nếu cần nhóm kỹ sư: `admin` đặt mật khẩu cho `h3`, đăng nhập `h3`, kiểm tra có Báo cáo, không có Kho, và chỉ thấy máy của Đơn vị thử nghiệm lâm sàng.
