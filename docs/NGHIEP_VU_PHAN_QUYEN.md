# Nghiệp vụ phân quyền theo vai trò

## Người dùng và phạm vi

Mỗi tài khoản được gán một vai trò. Vai trò xác định thao tác được phép, chẳng hạn xem, sửa, nhập hoặc xuất. Phân công khoa/phòng xác định dữ liệu được truy cập trong các nghiệp vụ có giới hạn theo khoa. Tài khoản phải đáp ứng cả hai điều kiện.

Quản trị hệ thống có toàn bộ quyền, gồm cả mã quyền được bổ sung sau này. Chỉ quản trị hệ thống được cấu hình vai trò và gán vai trò cho tài khoản. Vai trò mặc định Quản trị hệ thống và Tổ kho, thiết bị giữ phạm vi toàn đơn vị theo quy tắc hiện hành. Vai trò tùy chỉnh dùng phạm vi khoa/phòng được phân công. Kho TVT và danh mục dùng chung có quy tắc riêng theo nghiệp vụ.

## Tạo và gán vai trò

1. Đăng nhập bằng tài khoản **Quản trị hệ thống**, mở **Vai trò và quyền**.
2. Chọn **Tạo vai trò**. Nhập mã duy nhất, tên và mô tả nếu cần. Mã vai trò được giữ cố định sau khi tạo.
3. Chọn quyền theo từng nhóm và bấm **Lưu**. Nếu người dùng cần thao tác qua một màn hình, cấp cả quyền xem để họ mở được màn hình đó. Ví dụ, vai trò chỉ xem thiết bị cần `devices.read`. Sửa, xóa và xuất là các quyền riêng.
4. Mở **Tài khoản**, tạo mới hoặc chọn **Sửa**, chọn vai trò và khoa/phòng được phân công rồi lưu. Trường **Loại tài khoản (tương thích)** phục vụ các luồng legacy trong giai đoạn chuyển đổi.
5. Dùng tài khoản đã gán để kiểm tra menu, thao tác và phạm vi dữ liệu. Nếu cần thu hồi, bỏ quyền trong vai trò để áp dụng cho mọi tài khoản đang dùng vai trò đó, hoặc đổi vai trò của riêng tài khoản cần thay đổi.

Trang vai trò hiển thị số tài khoản đang được gán. Muốn vô hiệu hóa hoặc xóa một vai trò tùy chỉnh, chuyển các tài khoản sang vai trò khác trước. Vai trò hệ thống được bảo vệ. API dùng khóa giao dịch chung khi đổi hoặc xóa tài khoản để hệ thống luôn giữ ít nhất một quản trị hệ thống. Thay đổi quyền và việc gán vai trò được ghi trong **Nhật ký hệ thống** cùng người thực hiện, thời điểm và giá trị trước/sau.

## Quyền khi đang đăng nhập

API đăng nhập và `GET /api/auth/me` trả vai trò được gán và danh sách quyền hiệu lực. Frontend dùng thông tin này để hiển thị menu, bảo vệ route và kiểm soát thao tác. Khi gặp `403`, frontend tải lại quyền của phiên. Người dùng phải tự thực hiện lại thao tác nếu cần.

Khi phân quyền mới được bật, backend đọc quyền và phạm vi hiện hành từ CSDL. Thu hồi quyền có hiệu lực ở yêu cầu tiếp theo dù token còn hạn. Thiếu quyền chức năng trả `403`. Nhiều API theo ID trả `404` khi bản ghi ở ngoài phạm vi.

Một số quyền cần cấp riêng:

| Tình huống | Quyền |
|---|---|
| Xem danh sách và xuất thiết bị | `devices.read`, `devices.export` |
| Xem, xuất và mở dữ liệu tài chính trong kiểm kê | `inventory.read`, `inventory.export`, `inventory.read_financial` |
| Xem kho, lập phiếu nhập và lập phiếu xuất | `warehouse.read`, `warehouse.import_stock`, `warehouse.export_stock` |
| Xem trước PDF, ký số và tải tài liệu thiết bị | `digital_signing.preview`, `digital_signing.use`, `devices.read` |
| Đọc và tải hồ sơ pháp lý | `legal_documents.read` |

Trong chế độ mới, tải tệp qua `/files`, `/captures` và `/hdbaotri` dùng phiên đăng nhập. Tài liệu thiết bị áp dụng quyền đọc và phạm vi thiết bị. Hồ sơ pháp lý áp dụng quyền đọc hồ sơ và phạm vi các thiết bị liên kết. Các đường tải này cần được chuyển tiếp đến API qua IIS.

## Chuyển đổi và nghiệm thu

1. Sao lưu CSDL và chọn bản sao kiểm thử. Chạy [bản vá schema](../scripts/patch_roles_permissions.sql) trước khi chạy API mới, sau đó chạy [script nạp quyền và vai trò](../scripts/seed_roles_permissions.sql) với mã hóa UTF-8.
2. Đối soát danh sách tài khoản chưa gán do script trả về. Xác nhận có quản trị hệ thống đăng nhập được và thấy hai mục **Vai trò và quyền** và **Tài khoản**.
3. Bật `Authorization__DevicePermissionsEnabled=true` trên API thử nghiệm và khởi động lại. Dù tên cờ dùng chữ Device, cờ điều khiển các nhóm nghiệp vụ đã chuyển. API quản trị vai trò và tài khoản dùng vai trò hệ thống cả trong chế độ tương thích.
4. Kiểm tra tài khoản chỉ xem, cập nhật trong và ngoài khoa, xuất Excel, tải tệp, thu hồi quyền trong phiên mở và thay đổi admin đồng thời. Với CA2 RS, nghiệm thu trên tài khoản chứng thư thử bằng quy trình ký thật riêng.
5. Khi phát hành, áp dụng schema và seed trước, rồi triển khai API và frontend cùng đợt. Nếu cần tắt cờ pilot để quay lại policy cũ, đối chiếu thay đổi vai trò đã phát sinh trước khi mở lại cho người dùng.

Tham chiếu [ma trận endpoint](MA_TRAN_PHAN_QUYEN.md) và [danh mục quyền](DANH_MUC_QUYEN.md).
