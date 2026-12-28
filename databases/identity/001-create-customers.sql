-- Run against the Pacific database. Safe to run again.
IF DB_NAME() IN (N'master', N'model', N'msdb', N'tempdb')
    THROW 50000, 'Run this script against the Pacific database, not a system database.', 1;

IF OBJECT_ID(N'dbo.Customers', N'U') IS NULL
    CREATE TABLE dbo.Customers
    (
        CustomerId   int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Customers PRIMARY KEY,
        Name         nvarchar(200)      NOT NULL,
        CreatedAtUtc datetime2          NOT NULL
    );
GO
