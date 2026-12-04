SET XACT_ABORT ON;
BEGIN TRY
    BEGIN TRANSACTION;
    IF OBJECT_ID(N'dbo.Taikhoan', N'U') IS NULL
        RAISERROR('QLTBYT account table is missing.', 16, 1);
    IF COL_LENGTH(N'dbo.Taikhoan', N'SigningUserId') IS NULL
        ALTER TABLE dbo.Taikhoan ADD SigningUserId nvarchar(128) NULL;
    IF COL_LENGTH(N'dbo.Taikhoan', N'SigningSerialNumber') IS NULL
        ALTER TABLE dbo.Taikhoan ADD SigningSerialNumber nvarchar(128) NULL;
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    DECLARE @ErrorMessage nvarchar(2048) = ERROR_MESSAGE();
    RAISERROR('%s', 16, 1, @ErrorMessage);
END CATCH;
