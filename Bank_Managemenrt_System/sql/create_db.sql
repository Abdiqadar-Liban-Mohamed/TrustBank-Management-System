-- TrustBank live SQL Server database schema
-- Run in SQL Server Management Studio or Azure Data Studio against your server.
-- Creates database TrustBank with all tables required by the application.

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'TrustBank')
    CREATE DATABASE TrustBank;
GO

USE TrustBank;
GO

-- Users (Admin, Employee, Client roles stored in Role column)
IF OBJECT_ID('dbo.Users','U') IS NULL
BEGIN
    CREATE TABLE dbo.Users (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        UserName NVARCHAR(100) NOT NULL UNIQUE,
        PasswordHash NVARCHAR(256) NOT NULL,
        Role NVARCHAR(50) NOT NULL,
        FullName NVARCHAR(200) NULL,
        IsDisabled BIT NOT NULL CONSTRAINT DF_Users_IsDisabled DEFAULT 0,
        CreatedAt DATETIME NOT NULL DEFAULT GETDATE()
    );
END
GO

-- Granular permissions per user (Finance, Loans, Deposits, etc.)
IF OBJECT_ID('dbo.UserPermissions','U') IS NULL
BEGIN
    CREATE TABLE dbo.UserPermissions (
        UserName NVARCHAR(100) NOT NULL PRIMARY KEY,
        Finance BIT NOT NULL DEFAULT 0,
        Loans BIT NOT NULL DEFAULT 0,
        Deposits BIT NOT NULL DEFAULT 0,
        Withdrawals BIT NOT NULL DEFAULT 0,
        Transfers BIT NOT NULL DEFAULT 0,
        Reports BIT NOT NULL DEFAULT 0,
        UserManagement BIT NOT NULL DEFAULT 0
    );
END
GO

-- Client bank accounts
IF OBJECT_ID('dbo.Accounts','U') IS NULL
BEGIN
    CREATE TABLE dbo.Accounts (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        FullName NVARCHAR(200) NOT NULL,
        AccountNumber NVARCHAR(50) NOT NULL UNIQUE,
        AccountType NVARCHAR(50) NOT NULL,
        Balance DECIMAL(18,2) NOT NULL DEFAULT 0,
        Status NVARCHAR(50) NOT NULL DEFAULT 'Active'
    );
END
GO

-- Deposits, withdrawals, and transfers
IF OBJECT_ID('dbo.Transactions','U') IS NULL
BEGIN
    CREATE TABLE dbo.Transactions (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        TransactionId NVARCHAR(20) NOT NULL,
        AccountNumber NVARCHAR(50) NOT NULL,
        CustomerName NVARCHAR(200) NOT NULL,
        Type NVARCHAR(50) NOT NULL,
        Amount DECIMAL(18,2) NOT NULL,
        Status NVARCHAR(50) NOT NULL DEFAULT 'Completed',
        HandledBy NVARCHAR(100) NULL,
        RelatedAccountNumber NVARCHAR(50) NULL,
        TransferDirection NVARCHAR(10) NULL,
        CreatedAt DATETIME NOT NULL DEFAULT GETDATE()
    );
    CREATE INDEX IX_Transactions_AccountNumber ON dbo.Transactions (AccountNumber);
    CREATE INDEX IX_Transactions_CreatedAt ON dbo.Transactions (CreatedAt DESC);
END
GO

-- Loans
IF OBJECT_ID('dbo.Loans','U') IS NULL
BEGIN
    CREATE TABLE dbo.Loans (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        LoanId NVARCHAR(20) NOT NULL,
        ClientName NVARCHAR(200) NOT NULL,
        AccountNumber NVARCHAR(50) NOT NULL,
        LoanAmount DECIMAL(18,2) NOT NULL,
        PaidAmount DECIMAL(18,2) NOT NULL DEFAULT 0,
        RemainingBalance DECIMAL(18,2) NOT NULL,
        Status NVARCHAR(50) NOT NULL DEFAULT 'Active',
        DueDate DATE NOT NULL,
        Guarantor NVARCHAR(200) NULL,
        Collateral NVARCHAR(500) NULL,
        CreatedAt DATETIME NOT NULL DEFAULT GETDATE(),
        CONSTRAINT UQ_Loans_LoanId UNIQUE (LoanId)
    );
END
GO

-- Login history / authentication audit
IF OBJECT_ID('dbo.LoginHistory','U') IS NULL
BEGIN
    CREATE TABLE dbo.LoginHistory (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        UserName NVARCHAR(100) NOT NULL,
        Role NVARCHAR(50) NULL,
        Success BIT NOT NULL,
        FailureReason NVARCHAR(200) NULL,
        ClientMachine NVARCHAR(200) NULL,
        CreatedAt DATETIME NOT NULL DEFAULT GETDATE()
    );
    CREATE INDEX IX_LoginHistory_CreatedAt ON dbo.LoginHistory (CreatedAt DESC);
END
GO

-- General audit trail (user actions, configuration changes, etc.)
IF OBJECT_ID('dbo.AuditLogs','U') IS NULL
BEGIN
    CREATE TABLE dbo.AuditLogs (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Category NVARCHAR(50) NOT NULL,
        Action NVARCHAR(100) NOT NULL,
        UserName NVARCHAR(100) NULL,
        Details NVARCHAR(1000) NULL,
        CreatedAt DATETIME NOT NULL DEFAULT GETDATE()
    );
    CREATE INDEX IX_AuditLogs_CreatedAt ON dbo.AuditLogs (CreatedAt DESC);
END
GO

PRINT 'TrustBank database schema ready.';
GO
