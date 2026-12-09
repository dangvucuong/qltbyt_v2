# Danh mục quyền và ánh xạ tài khoản

Danh mục dùng mã `module.action` cố định. Ứng dụng định nghĩa mã, tên hiển thị và nhóm chức năng. Quản trị hệ thống chọn quyền từ danh mục, cấu hình vai trò tùy chỉnh và gán một vai trò cho mỗi tài khoản. Vai trò `SYSTEM_ADMIN` có toàn bộ quyền, kể cả quyền bổ sung sau này.

| Nhóm | Mã quyền |
|---|---|
| Tổng quan | `dashboard.read` |
| Thiết bị | `devices.read`, `devices.create`, `devices.update`, `devices.delete`, `devices.import`, `devices.export`, `devices.transfer`, `devices.print` |
| Tệp và hồ sơ thiết bị | `device_files.manage`, `device_documents.update` |
| Vật tư đi kèm | `device_supplies.manage`, `device_supplies.import` |
| Sự kiện | `device_events.read`, `device_events.create`, `device_events.update`, `device_events.attach`, `event_keywords.read`, `event_keywords.create` |
| Nhật ký sử dụng | `usage_logs.read`, `usage_logs.create`, `legacy_usage.capture`, `legacy_usage.create` |
| Kiểm kê | `inventory.read`, `inventory.export`, `inventory.read_financial` |
| Báo cáo | `reports.read`, `reports.export` |
| Kho TVT | `warehouse.read`, `warehouse.manage`, `warehouse.import_stock`, `warehouse.export_stock`, `warehouse.import_catalog`, `warehouse.report_read`, `warehouse.report_export` |
| Gói thầu | `bidding.read`, `bidding.manage` |
| Khoa/phòng | `organizations.read`, `organizations.create`, `organizations.import`, `organizations.update`, `organizations.delete` |
| Nhân sự | `personnel.read`, `personnel.create`, `personnel.update`, `personnel.delete` |
| Hồ sơ pháp lý | `legal_documents.read`, `legal_documents.create`, `legal_documents.update`, `legal_documents.attach`, `legal_documents.delete` |
| Ký số | `digital_signing.preview`, `digital_signing.use` |
| Danh mục | `master_data.read`, `master_data.create`, `master_data.update`, `master_data.delete` |
| Tài khoản và vai trò | `users.read`, `users.create`, `users.update`, `users.delete`, `roles.read`, `roles.manage`, `users.assign_role` |
| Thông báo và audit | `notifications.read`, `notifications.mark_read`, `audit_logs.read` |

## Ánh xạ dữ liệu cũ

Áp dụng từ trên xuống. Với mỗi nhóm hợp lệ, seed quyền theo policy API tương ứng trong ma trận, sau đó áp dụng các quy tắc chi tiết bên dưới.

| Điều kiện cũ | Vai trò đích | Policy nghiệp vụ được giữ |
|---|---|---|
| `Admin = 1` hoặc `LoaiTK = 0` | `SYSTEM_ADMIN` | Toàn bộ |
| `LoaiTK = 1` | `EQUIPMENT_TECHNICIAN` | U, T, ReportsAccess, BiddingAccess |
| `LoaiTK = 2` | `REGIONAL_ENGINEER` | U, ReportsAccess |
| `LoaiTK = 3` | `NETWORK_STAFF` | U, WarehouseAccess |
| `LoaiTK` null hoặc giá trị khác | Chờ duyệt | Đưa vào danh sách đối soát trước khi bật policy mới |

## Quy tắc áp dụng

- **Sửa thiết bị.** Giữ policy U của API khi seed `devices.update`. Khi chuyển module thiết bị, đối chiếu riêng các giới hạn trong form và service, đồng thời kiểm tra thiết bị theo khoa.
- **Kiểm kê.** Cấp `inventory.read` và `inventory.export` theo U. Chỉ Admin và Technician có `inventory.read_financial`. Khi chuyển, áp dụng quyền tài chính tương ứng ở dữ liệu hiển thị và tệp xuất.
- **Báo cáo kho.** Seed `warehouse.report_export` theo ReportsAccess và seed các quyền vận hành kho theo WarehouseAccess. Quyền `warehouse.export_stock` dùng để lập phiếu xuất kho.
- **Gán vai trò.** Giới hạn `roles.read`, `roles.manage` và `users.assign_role` cho quản trị hệ thống. Kiểm tra quyền gán tại mọi đường lưu tài khoản có nhận RoleId, kể cả alias POST. Giữ ít nhất một quản trị hệ thống hoạt động.
- **Phạm vi dữ liệu.** Giữ cấu hình khoa/phòng và quy tắc lọc nghiệp vụ độc lập khi chuyển. Các trang chỉnh sửa có thể cần quyền đọc đi kèm. Kiểm tra riêng các API đọc danh mục dùng để mở form.
- Quyền phê duyệt kiểm kê sẽ được bổ sung khi có nghiệp vụ tương ứng. Đăng nhập, hồ sơ cá nhân và kiểm tra vận hành tiếp tục theo quy tắc phiên hoặc công khai hiện có.

Nguồn đối chiếu: [Ma trận hiện trạng](MA_TRAN_PHAN_QUYEN.md), [RoleMapper.cs](../QLTBYT.API/Helpers/RoleMapper.cs), [Program.cs](../QLTBYT.API/Program.cs).
