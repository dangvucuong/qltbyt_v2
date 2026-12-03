# Dịch vụ email nhắc hạn kiểm định

Áp dụng `scripts/patch_inspection_reminders.sql` vào database QLTBYT. Từ thư mục repo, tạo gói chạy trên Windows bằng .NET SDK 7.0.306 hoặc SDK mới hơn có hỗ trợ build `net7.0`.

```powershell
dotnet publish QLTBYT.Reminders/QLTBYT.Reminders.csproj -c Release -r win-x64 --self-contained true -o D:\QLTBYT\Reminders
```

Tạo `reminders.settings.json` cạnh file `QLTBYT.Reminders.exe`. Cấp quyền đọc file cấu hình cho tài khoản chạy dịch vụ và giữ mật khẩu SMTP trong cấu hình riêng trên server.

```json
{
  "ConnectionStrings": {
    "DefaultConnection": ""
  },
  "InspectionReminders": {
    "DryRun": true
  },
  "Smtp": {
    "Enabled": false,
    "Host": "pro214.emailserver.vn",
    "Port": 465,
    "UseSsl": true,
    "User": "info@dvctechflow.com",
    "Password": "",
    "From": "info@dvctechflow.com"
  },
  "Logging": {
    "EventLog": {
      "LogLevel": {
        "Default": "Warning",
        "QLTBYT.Reminders": "Information"
      }
    }
  }
}
```

Điền cấu hình SQL và thử một lượt ở PowerShell bằng tài khoản có quyền truy cập SQL.

```powershell
& 'D:\QLTBYT\Reminders\QLTBYT.Reminders.exe' --InspectionReminders:RunOnce=true
```

Ở chế độ DryRun, dịch vụ chỉ đếm các cặp thiết bị và người nhận đủ điều kiện. Sau khi đối chiếu danh mục, cài dịch vụ từ PowerShell quản trị. Cấu hình tài khoản chạy dịch vụ có quyền đọc hồ sơ thiết bị và tài khoản, cùng quyền đọc, thêm và cập nhật bảng `dbo.InspectionReminderDelivery`, ngoài quyền kết nối SQL.

```powershell
New-Service -Name 'QLTBYT-InspectionReminders' -BinaryPathName '"D:\QLTBYT\Reminders\QLTBYT.Reminders.exe"' -StartupType Automatic
```

Điền cấu hình SMTP, đặt `Smtp:Enabled` thành `true`, `InspectionReminders:DryRun` thành `false` và đặt `InspectionReminders:LegacyJobEnabled` thành `false` trong cấu hình của API. Khởi động lại API và dùng `Start-Service QLTBYT-InspectionReminders`. Theo dõi Application Event Log và bảng `dbo.InspectionReminderDelivery` để kiểm tra lượt gửi.

Dịch vụ chạy lúc 06:00 giờ Việt Nam và rà bù khi khởi động. Lỗi SMTP được thử lại sau khoảng 15 phút, tối đa 5 lần gửi. Một thư ứng với một thiết bị và một tài khoản nhận. Nếu tiến trình dừng sau khi SMTP nhận thư và trước khi SQL ghi nhận, lần thử lại có thể gửi lại thư đó.
