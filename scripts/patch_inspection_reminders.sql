-- NULL uses the application default of 90 days. Zero means the expiry date.
-- Apply to the QLTBYT database before deploying the reminder feature.
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.Quanlythietbi', N'U') IS NULL
        RAISERROR('QLTBYT device table is missing in the selected database.', 16, 1);

    IF COL_LENGTH(N'dbo.Quanlythietbi', N'InspectionReminderDays') IS NULL
        ALTER TABLE dbo.Quanlythietbi ADD InspectionReminderDays int NULL;

    IF OBJECT_ID(N'dbo.CK_Quanlythietbi_InspectionReminderDays', N'C') IS NULL
        EXEC(N'ALTER TABLE dbo.Quanlythietbi WITH CHECK ADD
            CONSTRAINT CK_Quanlythietbi_InspectionReminderDays
            CHECK (InspectionReminderDays >= 0);');

    IF OBJECT_ID(N'dbo.InspectionReminderDelivery', N'U') IS NULL
    BEGIN
        -- Keep delivery history independently of device and account deletion.
        CREATE TABLE dbo.InspectionReminderDelivery
        (
            DeviceId int NOT NULL,
            InspectionExpiryDate date NOT NULL,
            RecipientUserId int NOT NULL,
            CreatedAtUtc datetime2(0) NOT NULL
                CONSTRAINT DF_InspectionReminderDelivery_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
            AttemptCount int NOT NULL
                CONSTRAINT DF_InspectionReminderDelivery_AttemptCount DEFAULT 0,
            LastAttemptAtUtc datetime2(0) NULL,
            NextAttemptAtUtc datetime2(0) NULL,
            LeaseUntilUtc datetime2(0) NULL,
            SentAtUtc datetime2(0) NULL,
            LastError nvarchar(1000) NULL,
            CONSTRAINT PK_InspectionReminderDelivery
                PRIMARY KEY (DeviceId, InspectionExpiryDate, RecipientUserId),
            CONSTRAINT CK_InspectionReminderDelivery_AttemptCount CHECK (AttemptCount >= 0)
        );
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;
    DECLARE @ErrorMessage nvarchar(2048) = ERROR_MESSAGE();
    RAISERROR('%s', 16, 1, @ErrorMessage);
END CATCH;
