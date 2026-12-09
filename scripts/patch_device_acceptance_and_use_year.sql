SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH('dbo.Quanlythietbi', 'Ngaynghiemthu') IS NULL
    ALTER TABLE dbo.Quanlythietbi ADD Ngaynghiemthu date NULL;

IF COL_LENGTH('dbo.Quanlythietbi', 'Namduavaosd') IS NULL
    ALTER TABLE dbo.Quanlythietbi ADD Namduavaosd int NULL
        CONSTRAINT CK_Quanlythietbi_Namduavaosd CHECK (Namduavaosd BETWEEN 1000 AND 9999);

COMMIT TRANSACTION;
