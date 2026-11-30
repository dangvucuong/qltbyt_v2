# Phương án đăng nhập bằng Active Directory

**Trạng thái:** chưa làm. Ghi lại để triển khai sau.  
**Phương án đã chốt hướng:** phương án 1 — AD kiểm tra mật khẩu, quyền vẫn nằm trong QLTBYT.

---

## Mục tiêu

Nhân viên đăng nhập QLTBYT bằng tên và mật khẩu Windows (Active Directory trên Windows Server). Không tạo mật khẩu riêng cho phần mềm.

AD chỉ trả lời «đúng người, đúng mật khẩu». Phần mềm vẫn quyết định được vào những mục nào và được xem máy khoa nào.

## Hai nơi, hai việc

| Việc | Nơi xử lý |
|---|---|
| Có phải nhân viên bệnh viện, mật khẩu Windows còn dùng được không | Active Directory |
| Loại tài khoản (ban lãnh đạo, tổ kho, kỹ sư khu vực, nhân viên khoa) và khoa được xem | Bảng tài khoản QLTBYT |

Không bỏ bảng tài khoản. Không lấy quyền khoa phòng từ cây thư mục AD.

## Luồng đăng nhập

Trang đăng nhập giữ nguyên: ô tên và ô mật khẩu.

1. Người dùng nhập tên đăng nhập Windows và mật khẩu Windows.
2. API hỏi AD mật khẩu đúng hay sai. Mật khẩu không lưu vào database phần mềm.
3. AD sai, tài khoản bị khóa hoặc mật khẩu hết hạn: báo đăng nhập thất bại. Đổi mật khẩu với CNTT, không đổi trong QLTBYT.
4. AD đúng: tìm trong bảng tài khoản một dòng trùng tên.
5. Có dòng: cấp phiên như hiện nay. Menu và khoa lấy từ loại tài khoản và khoa đã gán.
6. AD đúng nhưng chưa có dòng trong phần mềm: không cho vào. Báo chưa được cấp quyền QLTBYT.

Ví dụ: AD chấp nhận `h42`. Trong phần mềm cũng có `h42`, loại nhân viên khoa, đã gán khoa. Người đó chỉ thấy máy của các khoa đó. Xóa dòng `h42` trong phần mềm thì mật khẩu Windows đúng vẫn không vào được.

## Tên đăng nhập

Tên trong QLTBYT trùng tên AD, phần trước dấu `@`. Ví dụ `h42`, không dùng cả `h42@benhvien.local`.

Cấp người mới:

1. CNTT đã có người đó trong AD.
2. Trong QLTBYT, thêm tài khoản cùng tên, chọn loại tài khoản và khoa. Mật khẩu lưu trong phần mềm không dùng cho người này.

Đổi loại tài khoản hoặc đổi khoa vẫn làm trong màn Tài khoản. Người đó đăng xuất rồi đăng nhập lại. Không sửa AD cho việc này.

## Tài khoản không qua AD

Giữ vài tài khoản nội bộ, ví dụ `admin`, đăng nhập bằng mật khẩu trong phần mềm. Dùng khi AD lỗi hoặc khi cấu hình hệ thống. Những tài khoản này không có trên AD, hoặc được đánh dấu là tài khoản nội bộ.

Nhân viên bệnh viện chỉ dùng mật khẩu Windows.

## Đổi mật khẩu

- Nhân viên đổi mật khẩu Windows trên máy bệnh viện hoặc nhờ CNTT reset trong AD. Lần đăng nhập sau dùng mật khẩu mới, phần mềm không cần cập nhật.
- Đổi mật khẩu và quên mật khẩu trong QLTBYT chỉ dành cho tài khoản nội bộ.
- Với tài khoản AD, không đổi mật khẩu Windows từ màn hình phần mềm.

## Máy chủ cần có trước khi làm

- API trong mạng bệnh viện, gọi được máy chủ AD.
- LDAPS cổng 636. Không gửi mật khẩu qua cổng 389 không mã hóa.
- Một tài khoản dịch vụ chỉ để đọc AD. Mật khẩu tài khoản này nằm trong cấu hình máy chủ, không phải mật khẩu từng nhân viên.
- Tên miền AD, ví dụ `benhvien.local`.

Nhân viên không cần máy đã join domain. Máy trong mạng bệnh viện vẫn gõ tên và mật khẩu. Máy ở nhà chỉ vào được nếu có đường mạng tới trang web và tới AD.

## Việc không đổi khi làm xong

Thiết bị, sự cố, kiểm kê, báo cáo, bốn nhóm quyền giữ nguyên. Sau khi AD xác nhận đúng người, phiên làm việc vẫn là phiên hiện tại của phần mềm.

## Không làm

- Không xóa bảng tài khoản để lấy hết quyền từ AD.
- Không bắt nhóm AD quyết định khoa được xem máy. Nhóm AD chỉ có thể gợi ý loại tài khoản sau này, nếu muốn. Khoa vẫn gán trong QLTBYT.
- Phương án vào thẳng không gõ mật khẩu (máy đã join domain) chưa chọn. Chỉ ghi nhận, không nằm trong phạm vi lần này.
