USE EWallet;
GO

SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.FraudDetections', N'U') IS NOT NULL
       AND OBJECT_ID(N'dbo.FraudReports', N'U') IS NOT NULL
    BEGIN
        THROW 51000,
            'Both FraudDetections and FraudReports exist; resolve the schema before migrating.',
            1;
    END;

    IF OBJECT_ID(N'dbo.FraudDetections', N'U') IS NOT NULL
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.FraudDetections)
        BEGIN
            THROW 51001,
                'FraudDetections contains rows that cannot be losslessly mapped to agent reports. Back up and migrate those rows manually first.',
                1;
        END;

        DROP TABLE dbo.FraudDetections;
    END;

    IF COL_LENGTH(N'dbo.Transactions', N'oldbalance_org') IS NULL
        ALTER TABLE dbo.Transactions ADD oldbalance_org DECIMAL(18,2) NULL;

    IF COL_LENGTH(N'dbo.Transactions', N'newbalance_orig') IS NULL
        ALTER TABLE dbo.Transactions ADD newbalance_orig DECIMAL(18,2) NULL;

    IF COL_LENGTH(N'dbo.Transactions', N'oldbalance_dest') IS NULL
        ALTER TABLE dbo.Transactions ADD oldbalance_dest DECIMAL(18,2) NULL;

    IF COL_LENGTH(N'dbo.Transactions', N'newbalance_dest') IS NULL
        ALTER TABLE dbo.Transactions ADD newbalance_dest DECIMAL(18,2) NULL;

    IF OBJECT_ID(N'dbo.FraudReports', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.FraudReports
        (
            Id BIGINT IDENTITY(1,1) NOT NULL
                CONSTRAINT PK_FraudReports PRIMARY KEY,

            TransactionId INT NOT NULL,

            ModelName NVARCHAR(50) NOT NULL
                CONSTRAINT DF_FraudReports_Model DEFAULT N'XGBoost',

            Prediction TINYINT NOT NULL,

            FraudScore DECIMAL(18,10) NOT NULL,

            RawModelOutput DECIMAL(18,8) NULL,

            Baseline DECIMAL(18,8) NULL,

            ExplanationMethod NVARCHAR(50) NULL,

            ShapExplanationJson NVARCHAR(MAX) NULL,

            AIReport NVARCHAR(MAX) NULL,

            CreatedAt DATETIME2(3) NOT NULL
                CONSTRAINT DF_FraudReports_CreatedAt DEFAULT SYSUTCDATETIME(),

            CONSTRAINT FK_FraudReports_Transaction
                FOREIGN KEY (TransactionId)
                REFERENCES dbo.Transactions(id_transaction),

            CONSTRAINT CK_FraudReports_FraudScore
                CHECK (FraudScore BETWEEN 0 AND 1),

            CONSTRAINT CK_FraudReports_Prediction
                CHECK (Prediction IN (0, 1)),

            CONSTRAINT CK_FraudReports_ShapJson
                CHECK (ShapExplanationJson IS NULL OR ISJSON(ShapExplanationJson) = 1)
        );
    END;

    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE name = N'IX_FraudReports_TransactionId'
          AND object_id = OBJECT_ID(N'dbo.FraudReports')
    )
    BEGIN
        CREATE INDEX IX_FraudReports_TransactionId
        ON dbo.FraudReports(TransactionId, CreatedAt DESC);
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
GO
