# Ma trận phân quyền hiện trạng

Phạm vi gồm các route khai báo trong `QLTBYT.API/Controllers`. Mã quyền trong bảng là đề xuất để duyệt ở bước 2. Số route tính cả alias; các đường dẫn bắt đầu từ `/api`.

## Quy tắc hiện hành

- A = `AdminOnly`, T = `TechnicianAndAbove` (Admin hoặc Technician), U = `AllUsers` (Admin, Technician hoặc User).
- `RoleMapper` cấp Admin khi `Admin = 1` hoặc `LoaiTK = 0`, Technician khi `LoaiTK = 1` và User cho các trường hợp còn lại. Khi phát JWT, `LoaiTK` null được biểu diễn là 3.
- Báo cáo cho Admin hoặc `LoaiTK` 0–2, gói thầu cho Admin hoặc 0–1, kho cho Admin hoặc 0/3. Các nhóm này cần ánh xạ riêng khi chuyển dữ liệu.
- Policy cấp controller và action áp dụng đồng thời. Kiểm tra quyền thao tác và kiểm tra phạm vi khoa/phòng là hai điều kiện độc lập.

## Ma trận theo controller

| Controller | Số route | Chính sách và thao tác hiện tại | Mã quyền dự kiến | Giao diện và phạm vi cần giữ |
|---|---:|---|---|---|
| AuthController | 7 | Công khai đăng nhập, quên/đặt lại mật khẩu. Đã xác thực cho `me`, hồ sơ ký GET/POST và đổi mật khẩu | Theo phiên và tài khoản hiện tại | Đăng nhập, Hồ sơ cá nhân |
| HealthController | 3 | Công khai health, ping, database | Ngoài danh mục vai trò | Kiểm tra vận hành |
| DashboardController | 1 | U cho summary | `dashboard.read` | Dashboard, lọc thiết bị theo khoa |
| DevicesController | 26 | U cho danh sách, chi tiết, máy con, lịch sử, vòng đời, hồ sơ pháp lý, tệp sự cố, vật tư và nhật ký. U cho sửa thiết bị, tạo sự kiện, tải tệp sự cố, QR. T cho tạo, tải tệp hồ sơ, hợp đồng, sửa hồ sơ pháp lý, capture, điều chuyển, mẫu và nhập vật tư, thêm/xóa vật tư, ghi nhật ký, nhập thiết bị. A cho xóa thiết bị | `devices.read/create/update/delete/import/transfer`, `device_files.manage`, `device_supplies.manage/import`, `device_events.create/attach`, `device_documents.update`, `usage_logs.read/create` | Danh sách, form, chi tiết, quét QR. Đối chiếu phạm vi thiết bị, khoa nguồn/đích, tệp và bản ghi con |
| EventsController | 7 | U cho danh sách, chi tiết và đọc tệp. T cho đọc/tạo từ khóa, tải tệp và cập nhật sự kiện | `device_events.read/update/attach`, `event_keywords.read/create` | Sự kiện và chi tiết thiết bị, lọc theo thiết bị |
| UsageLogsController | 2 | U xem, T ghi | `usage_logs.read/create` | Nhật ký sử dụng, giới hạn thiết bị |
| LegacyUsageJournalController | 3 | U xem, capture và ghi | `usage_logs.read`, `legacy_usage.capture/create` | Nhật ký legacy, đối chiếu riêng phạm vi và quyền ghi |
| AssetInventoryController | 2 | U xem và xuất | `inventory.read/export/read_financial` | Kiểm kê tài sản, lọc theo khoa. Quyền xem tài chính hiện phụ thuộc role trong service |
| ReportsController | 16 | ReportsAccess cho summary/grid, xuất thiết bị/tài sản/hạn kiểm định/sự kiện/kho, bốn mẫu in theo thiết bị, và năm route baocao | `reports.read/export`, `devices.export/print`, `warehouse.report_export` | Báo cáo, in phiếu và xuất dữ liệu. Đối chiếu kho riêng; báo cáo thiết bị dùng tập thiết bị theo khoa |
| WarehouseController | 10 | WarehouseAccess cho xem/tạo/nhập danh mục, xem/tạo lô, phiếu nhập/xuất và báo cáo | `warehouse.read/manage/import_stock/export_stock/import_catalog/report_read` | Kho TVT. Rà phạm vi theo nghiệp vụ kho khi chuyển |
| BiddingController | 6 | BiddingAccess cho danh sách, chi tiết và thiết bị theo gói. A cho tạo/sửa/xóa | `bidding.read/manage` | Gói thầu và thiết bị theo gói. Đối chiếu danh mục gói thầu dùng chung |
| OrganizationsController | 6 | U cho danh sách/chi tiết, A cho tạo/nhập/sửa/xóa | `organizations.read/create/import/update/delete` | Trang quản trị và danh mục chọn khoa/phòng. Đối chiếu phạm vi danh sách và chi tiết |
| PersonnelController | 5 | T cho danh sách/chi tiết/tạo/sửa/xóa | `personnel.read/create/update/delete` | Nhân sự, đối chiếu phạm vi khoa/phòng |
| LegalDocumentsController | 6 | T cho danh sách/chi tiết/tạo/sửa/tải tệp. A cho xóa | `legal_documents.read/create/update/attach/delete` | Hồ sơ pháp lý, đối chiếu phạm vi hồ sơ và tệp |
| PrintSigningController | 4 | T cho hai route preview, ký và trạng thái | `digital_signing.preview/use` | In/ký theo thiết bị và tệp, đối chiếu chủ phiên ký và phạm vi thiết bị |
| MasterDataController | 9 | U cho đọc tám nhóm danh mục và gói thầu | `master_data.read` | Dữ liệu tra cứu dùng trong form nghiệp vụ |
| AdminSettingsController | 24 | A cho tạo/sửa/xóa tám nhóm danh mục | `master_data.create/update/delete` | Trang quản trị danh mục dùng chung |
| UsersController | 7 | A cho danh sách/chi tiết/tạo/sửa/xóa. Sửa và xóa có alias POST | `users.read/create/update/delete` | Tài khoản. Quyền gán vai trò hệ thống chỉ dành cho quản trị hệ thống |
| NotificationsController | 3 | U cho danh sách, đánh dấu một hoặc tất cả đã đọc | `notifications.read/mark_read` | Thông báo theo người dùng và quy tắc nghiệp vụ hiện hành |
| SystemAuditLogsController | 1 | A xem nhật ký | `audit_logs.read` | Nhật ký hệ thống |

## Chênh lệch cần đối chiếu trước khi seed

- Route tạo/sửa thiết bị và route in/ký trong `App.tsx` chỉ nằm trong nhóm đăng nhập. API tạo và ký yêu cầu T, in phiếu qua API báo cáo yêu cầu ReportsAccess, còn sửa thiết bị có policy U. Cần đối chiếu tiếp điều kiện trong trang và service khi duyệt ma trận.
- Trang khoa/phòng nằm dưới guard admin trong khi API đọc được dùng bởi các nhóm đăng nhập khác.
- Kiểm kê cho các nhóm đăng nhập xem và xuất theo policy U. `ReportService.Kiemke.cs` còn dùng role để quyết định trường tài chính. Kiểm thử riêng hiển thị và xuất.
- Xuất báo cáo kho qua ReportsAccess, còn trang và API kho dùng WarehouseAccess. Cần chốt quyền xuất báo cáo kho độc lập.
- Danh mục gói thầu có đường đọc trong MasterDataController và BiddingController với policy khác nhau. Cần xác định dữ liệu tra cứu mà form thiết bị cần.
- Tạo vai trò, gán vai trò và phê duyệt kiểm kê chưa có route tương ứng trong ma trận hiện trạng. Quản trị hệ thống mới sẽ có toàn quyền chức năng; mỗi tài khoản dùng một vai trò.

## Kiểm tra khi chuyển từng nhóm

- Pilot thiết bị dùng `Authorization__DevicePermissionsEnabled=true` khi chạy API trên CSDL đã vá và seed. Mặc định 26 route trong DevicesController giữ policy cũ. Khi bật, API đọc quyền và phạm vi khoa/phòng hiện hành từ CSDL. SYSTEM_ADMIN và EQUIPMENT_TECHNICIAN hệ thống giữ phạm vi toàn bộ như trước.
- Cùng cờ pilot áp dụng cho EventsController, UsageLogsController, AssetInventoryController và ReportsController. Báo cáo kho dùng quyền xuất kho báo cáo riêng, còn phiếu in dùng quyền in thiết bị. Nhật ký legacy chỉ trả thông báo ngừng hỗ trợ.
- Trong kiểm kê, `inventory.read_financial` mở dữ liệu tài chính trên JSON và Excel. Khi thiếu quyền này, bộ lọc theo các trường bị ẩn cũng được bỏ qua.
- Cờ pilot cũng áp dụng cho Khoa/phòng và Nhân sự. Danh sách, chi tiết, cập nhật và xóa theo ID dùng phạm vi khoa hiện hành. Tạo và nhập khoa mới dùng quyền danh mục riêng. Khi điều chuyển nhân sự, cả khoa hiện tại và khoa đích phải thuộc phạm vi.
- Kho TVT dùng quyền riêng cho xem, quản lý danh mục, nhập danh mục, lập phiếu nhập, lập phiếu xuất và xem báo cáo. Kho dùng dữ liệu dùng chung theo schema hiện tại. Gói thầu là danh mục dùng chung, còn danh sách và số lượng thiết bị trong gói áp dụng phạm vi khoa.
- Hồ sơ pháp lý và Ký số dùng cùng cờ pilot. Tài khoản giới hạn theo khoa chỉ truy cập hồ sơ có liên kết thiết bị xác định được và mọi thiết bị liên kết đều trong phạm vi. Phiên ký kiểm tra chủ phiên, thiết bị và quyền ký hiện hành.
- Danh mục dùng quyền riêng để đọc, tạo, sửa và xóa. Nhật ký hệ thống dùng `audit_logs.read` độc lập. Cả hai áp dụng cùng cờ pilot.
- Tổng quan dùng `dashboard.read` và lưu cache theo phạm vi khoa hiện hành. Thông báo dùng quyền xem và đánh dấu đã đọc riêng, giới hạn theo người nhận.
- Controller nghiệp vụ dùng policy theo mã quyền. Các policy role cũ vẫn phục vụ chế độ tương thích khi tắt pilot. Route xác thực cá nhân và health giữ quy tắc riêng. Khi bật pilot, tải tệp tĩnh qua API cũng kiểm tra quyền và phạm vi.

- Đối chiếu menu, route và nút theo từng vai trò cũ. Dùng các ca Admin, Technician và hai nhóm User có `LoaiTK` 2/3.
- Với mỗi thao tác nghiệp vụ, kiểm tra đủ quyền trong khoa, thiếu quyền trong khoa và đủ quyền ngoài khoa. Bao phủ danh sách, theo ID, thao tác ghi, nhập và xuất.
- Đối chiếu kết quả từng nhóm với hành vi hiện tại trước khi bật policy mới.
