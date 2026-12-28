-- Creates the Pacific database. Run against master. Safe to run again.
IF DB_ID(N'Pacific') IS NULL
    CREATE DATABASE [Pacific];
GO
