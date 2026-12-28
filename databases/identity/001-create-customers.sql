-- Run against the Pacific database. Safe to run again.
-- Only Pacific, and the databases the tests create for themselves.
IF DB_NAME() <> N'Pacific' AND DB_NAME() NOT LIKE N'Pacific[_]test[_]%'
    THROW 50000, 'Run this script against the Pacific database.', 1;

IF OBJECT_ID(N'dbo.Customers', N'U') IS NULL
    CREATE TABLE dbo.Customers
    (
        CustomerId   int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Customers PRIMARY KEY,
        Name         nvarchar(200)      NOT NULL,
        CreatedAtUtc datetime2          NOT NULL
    );
GO
