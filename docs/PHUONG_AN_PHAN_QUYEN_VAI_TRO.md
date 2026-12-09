# Kế hoạch quản lý vai trò và quyền chức năng

## Mục tiêu

Admin tạo vai trò, chọn quyền theo từng thao tác và gán vai trò cho tài khoản đăng nhập. Vai trò xác định thao tác được phép. Phân công khoa/phòng hiện tại tiếp tục xác định phạm vi dữ liệu mà tài khoản được xem hoặc cập nhật.

## Hiện trạng

Quản trị hệ thống có toàn bộ quyền chức năng, được cấu hình quyền cho vai trò tùy chỉnh và gán một vai trò cho từng tài khoản. Vai trò quản trị hệ thống luôn giữ toàn bộ quyền, kể cả quyền mới được bổ sung. Phân công khoa/phòng tiếp tục xác định phạm vi dữ liệu theo quy tắc hiện hành.

- API dùng các vai trò cố định `Admin`, `Technician`, `User` và một số policy dựa vào `LoaiTK` trong `QLTBYT.API/Program.cs`.
- Giao diện dùng role và `accountType` để hiển thị chức năng trong `qltbyt-frontend/src/utils/permissions.ts`.
- Backend giới hạn phạm vi dữ liệu theo khoa qua `CurrentUserService` và các service nghiệp vụ. Cần rà soát cả danh sách, chi tiết, thao tác ghi, nhập và xuất dữ liệu.

## Mô hình dữ liệu

| Thành phần | Nội dung |
| --- | --- |
| `Roles` | ID, mã duy nhất, tên, mô tả, trạng thái và cờ vai trò hệ thống |
| `Permissions` | Mã quyền ổn định, tên hiển thị, nhóm chức năng và mô tả |
| `RolePermissions` | Liên kết vai trò với quyền, khóa duy nhất theo cặp |
| `Taikhoan.RoleId` | Khóa tham chiếu vai trò. Phiên bản đầu dùng một vai trò cho mỗi tài khoản |

Ứng dụng định nghĩa danh mục quyền. Admin chọn quyền có sẵn khi cấu hình vai trò. Ví dụ nhóm thiết bị có `devices.read`, `devices.create`, `devices.update`, `devices.delete`, `devices.import` và `devices.export`. Tách quyền xem báo cáo, phê duyệt kiểm kê và ký số nếu các thao tác đó có thể cấp độc lập. Với quyền có điều kiện, giao diện giải thích các quyền cần cấp kèm, chẳng hạn quyền xem hồ sơ để mở trang chỉnh sửa.

## Quản trị và thực thi quyền

1. Thêm mục **Vai trò và quyền** trong quản trị. Hiển thị danh sách vai trò và số tài khoản đang dùng. Cho phép tạo, đổi tên, sửa mô tả, chọn quyền theo nhóm và lưu toàn bộ cấu hình trong một giao dịch.
2. Thêm chọn vai trò trong trang **Tài khoản**, bên cạnh cấu hình khoa/phòng hiện tại. Chặn vô hiệu hóa hoặc xóa vai trò còn được gán. Bảo vệ vai trò quản trị hệ thống và chặn thao tác làm mất tài khoản quản trị hệ thống hoạt động cuối cùng, kể cả khi nhiều admin thao tác đồng thời.
3. Ánh xạ từng endpoint sang mã quyền. API đọc vai trò và quyền hiện hành của tài khoản, trả `403` nếu thiếu quyền và tiếp tục áp dụng giới hạn khoa/phòng đối với dữ liệu. Trang chi tiết và thao tác ghi theo ID cũng phải kiểm tra phạm vi.
4. Cung cấp danh sách quyền hiệu lực cho frontend qua API phiên đăng nhập. Dùng danh sách này để điều khiển menu, route và nút thao tác. Tải lại quyền khi nhận phản hồi mất quyền. API vẫn thực thi quyền ngay ở yêu cầu sau khi quyền bị thu hồi, kể cả với phiên đăng nhập đang mở.
5. Ghi nhật ký tạo và đổi vai trò, thay đổi quyền và gán vai trò cho tài khoản. Nhật ký lưu người thực hiện, thời điểm và các quyền hoặc vai trò trước và sau khi đổi.

## Triển khai

1. **Lập ma trận hiện trạng.** Liệt kê endpoint, thao tác frontend, policy API, điều kiện `LoaiTK` và phạm vi khoa. Đối chiếu các chỗ giao diện và API áp dụng điều kiện khác nhau trước khi chốt quyền mặc định.
2. **Tạo schema và chuyển tài khoản.** Viết bản vá có thể chạy lại, thêm danh mục quyền và vai trò mặc định theo hành vi hiện tại. Ánh xạ theo tổ hợp role và `LoaiTK` khi cần. Báo riêng tài khoản chưa ánh xạ được để admin duyệt trước khi bật phân quyền mới.
3. **Triển khai API và giao diện.** Hoàn thiện quản trị vai trò, gán tài khoản và kiểm quyền theo ma trận. Chuyển policy cũ theo từng nhóm đã bao phủ. Giữ các cột legacy trong giai đoạn chuyển đổi để hỗ trợ đối soát và quay lại phiên bản trước.
4. **Chạy thử trên bản sao CSDL.** Sao lưu, chạy bản vá, đối chiếu quyền của từng nhóm tài khoản và kiểm thử các trường hợp bên dưới. Khi triển khai chính thức, áp dụng schema và dữ liệu quyền trước khi bật API và frontend mới. Nếu phải quay lại phiên bản cũ, đối soát thay đổi quyền phát sinh trong thời gian chạy bản mới trước khi mở lại hệ thống.

## Tiêu chí nghiệm thu

- Admin tạo vai trò chỉ có quyền xem. Tài khoản được gán vai trò mở được trang thiết bị và nhận `403` khi gọi API sửa, xóa hoặc xuất nếu thiếu quyền tương ứng.
- Tài khoản có quyền sửa vẫn bị chặn khi sửa thiết bị ngoài khoa được phân công, kể cả gọi API trực tiếp bằng ID. Danh sách, báo cáo và xuất dữ liệu áp dụng cùng phạm vi.
- Thu hồi quyền hoặc đổi vai trò có hiệu lực ở yêu cầu API tiếp theo với phiên đăng nhập đang mở.
- Tài khoản thường bị chặn khi gọi API quản trị vai trò. Hệ thống luôn giữ ít nhất một tài khoản quản trị hệ thống đang hoạt động.
- Kết quả đối chiếu xác nhận các nhóm tài khoản cũ giữ đúng quyền đã duyệt. Chạy lại bản vá không tạo vai trò, quyền hoặc liên kết trùng.
