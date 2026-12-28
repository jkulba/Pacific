-- Run against the Pacific database, after 001. Safe to run again.
-- Only Pacific, and the databases the tests create for themselves.
IF DB_NAME() <> N'Pacific' AND DB_NAME() NOT LIKE N'Pacific[_]test[_]%'
    THROW 50000, 'Run this script against the Pacific database.', 1;

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
    CREATE TABLE dbo.Users
    (
        UserId             uniqueidentifier NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
        CustomerId         int              NOT NULL
            CONSTRAINT FK_Users_Customers REFERENCES dbo.Customers (CustomerId),
        UserName           nvarchar(256)    NOT NULL,
        NormalizedUserName nvarchar(256)    NOT NULL CONSTRAINT UQ_Users_NormalizedUserName UNIQUE,
        PasswordHash       varbinary(512)   NOT NULL,
        PepperKeyId        nvarchar(64)     NOT NULL,
        SecurityStamp      nvarchar(64)     NOT NULL,
        AccessFailedCount  int              NOT NULL,
        LockoutEndUtc      datetime2        NULL,
        IsDisabled         bit              NOT NULL,
        CreatedAtUtc       datetime2        NOT NULL
    );
GO
