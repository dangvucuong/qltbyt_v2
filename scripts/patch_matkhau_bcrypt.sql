-- Bắt buộc khi deploy: hash BCrypt dài 60 ký tự; cột legacy thường nvarchar(50).
-- Chạy trên DB production (db_QLTBYT) bằng tài khoản có quyền ALTER TABLE.

IF COL_LENGTH('dbo.Taikhoan', 'Matkhau') IS NOT NULL
   AND COL_LENGTH('dbo.Taikhoan', 'Matkhau') < 200
BEGIN
    ALTER TABLE dbo.Taikhoan ALTER COLUMN Matkhau NVARCHAR(200) NULL;
    PRINT 'Đã mở rộng Taikhoan.Matkhau → NVARCHAR(200).';
END
ELSE
BEGIN
    PRINT 'Taikhoan.Matkhau đã đủ dài (hoặc không tồn tại).';
END

-- Kiểm tra
SELECT
    c.name AS ColumnName,
    t.name AS TypeName,
    c.max_length AS LengthBytes,
    CASE WHEN t.name LIKE N'n%' THEN c.max_length / 2 ELSE c.max_length END AS LengthChars
FROM sys.columns c
JOIN sys.types t ON c.user_type_id = t.user_type_id
WHERE c.object_id = OBJECT_ID(N'dbo.Taikhoan')
  AND c.name = N'Matkhau';
