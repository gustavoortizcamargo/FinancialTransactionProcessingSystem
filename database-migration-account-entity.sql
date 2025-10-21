-- Migration: Add Account Entity
-- Description: Creates the Accounts table with support for financial operations
-- Date: 2025-01-07

-- Create Accounts Table
CREATE TABLE [dbo].[Accounts] (
    [Id] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWID(),
    [AccountId] NVARCHAR(50) NOT NULL,
    [CustomerId] UNIQUEIDENTIFIER NOT NULL,
    
    -- Balance (Money Value Object)
    [Balance] DECIMAL(18,2) NOT NULL DEFAULT 0,
    [BalanceCurrency] NVARCHAR(3) NOT NULL DEFAULT 'BRL',
    
    -- Reserved Balance (Money Value Object)
    [ReservedBalance] DECIMAL(18,2) NOT NULL DEFAULT 0,
    [ReservedBalanceCurrency] NVARCHAR(3) NOT NULL DEFAULT 'BRL',
    
    -- Credit Limit (Money Value Object)
    [CreditLimit] DECIMAL(18,2) NOT NULL DEFAULT 0,
    [CreditLimitCurrency] NVARCHAR(3) NOT NULL DEFAULT 'BRL',
    
    -- Account Properties
    [Currency] NVARCHAR(3) NOT NULL DEFAULT 'BRL',
    [Status] INT NOT NULL DEFAULT 1, -- 1=Active, 2=Inactive, 3=Blocked
    
    -- Audit Fields
    [CreatedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    [UpdatedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    
    -- Foreign Key
    CONSTRAINT [FK_Accounts_Users_CustomerId] 
        FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[Users]([Id]) ON DELETE NO ACTION
);

-- Create Unique Index on AccountId (Business Key)
CREATE UNIQUE INDEX [IX_Accounts_AccountId] 
    ON [dbo].[Accounts]([AccountId]);

-- Create Index on CustomerId for efficient lookups
CREATE INDEX [IX_Accounts_CustomerId] 
    ON [dbo].[Accounts]([CustomerId]);

-- Create Index on Status for filtering
CREATE INDEX [IX_Accounts_Status] 
    ON [dbo].[Accounts]([Status]);

-- Create Index on CreatedAt for sorting
CREATE INDEX [IX_Accounts_CreatedAt] 
    ON [dbo].[Accounts]([CreatedAt]);

GO

-- Add sample data (optional)
/*
-- Create a test account
INSERT INTO [dbo].[Accounts] (
    [Id],
    [AccountId],
    [CustomerId],
    [Balance],
    [BalanceCurrency],
    [ReservedBalance],
    [ReservedBalanceCurrency],
    [CreditLimit],
    [CreditLimitCurrency],
    [Currency],
    [Status],
    [CreatedAt],
    [UpdatedAt]
)
VALUES (
    NEWID(),
    'ACC-001',
    (SELECT TOP 1 Id FROM Users WHERE IsActive = 1),
    0.00,
    'BRL',
    0.00,
    'BRL',
    500.00,
    'BRL',
    'BRL',
    1,
    GETUTCDATE(),
    GETUTCDATE()
);
*/

GO

-- Stored Procedure for Getting Account with Lock (for concurrency control)
CREATE OR ALTER PROCEDURE [dbo].[sp_GetAccountWithLock]
    @AccountId NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        [Id],
        [AccountId],
        [CustomerId],
        [Balance],
        [BalanceCurrency],
        [ReservedBalance],
        [ReservedBalanceCurrency],
        [CreditLimit],
        [CreditLimitCurrency],
        [Currency],
        [Status],
        [CreatedAt],
        [UpdatedAt]
    FROM [dbo].[Accounts] WITH (UPDLOCK, HOLDLOCK)
    WHERE [AccountId] = @AccountId;
END;

GO

-- View for Account Balance Summary
CREATE OR ALTER VIEW [dbo].[vw_AccountBalanceSummary]
AS
SELECT 
    a.[Id],
    a.[AccountId],
    a.[CustomerId],
    u.[Name] AS CustomerName,
    u.[Email] AS CustomerEmail,
    a.[Balance],
    a.[ReservedBalance],
    (a.[Balance] + a.[CreditLimit] - a.[ReservedBalance]) AS AvailableBalance,
    a.[CreditLimit],
    a.[Currency],
    CASE a.[Status]
        WHEN 1 THEN 'Active'
        WHEN 2 THEN 'Inactive'
        WHEN 3 THEN 'Blocked'
        ELSE 'Unknown'
    END AS StatusName,
    a.[CreatedAt],
    a.[UpdatedAt]
FROM [dbo].[Accounts] a
INNER JOIN [dbo].[Users] u ON a.[CustomerId] = u.[Id];

GO

-- Function to Calculate Available Balance
CREATE OR ALTER FUNCTION [dbo].[fn_CalculateAvailableBalance]
(
    @Balance DECIMAL(18,2),
    @ReservedBalance DECIMAL(18,2),
    @CreditLimit DECIMAL(18,2)
)
RETURNS DECIMAL(18,2)
AS
BEGIN
    RETURN (@Balance + @CreditLimit - @ReservedBalance);
END;

GO

-- Trigger to update UpdatedAt automatically
CREATE OR ALTER TRIGGER [trg_Accounts_UpdateTimestamp]
ON [dbo].[Accounts]
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    
    UPDATE a
    SET [UpdatedAt] = GETUTCDATE()
    FROM [dbo].[Accounts] a
    INNER JOIN inserted i ON a.[Id] = i.[Id];
END;

GO

-- Audit Trail Table for Account Operations (optional)
CREATE TABLE [dbo].[AccountOperationAudit] (
    [Id] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWID(),
    [AccountId] NVARCHAR(50) NOT NULL,
    [OperationType] NVARCHAR(50) NOT NULL, -- credit, debit, reserve, capture, reversal
    [Amount] DECIMAL(18,2) NOT NULL,
    [BalanceBefore] DECIMAL(18,2) NOT NULL,
    [BalanceAfter] DECIMAL(18,2) NOT NULL,
    [ReservedBalanceBefore] DECIMAL(18,2) NOT NULL,
    [ReservedBalanceAfter] DECIMAL(18,2) NOT NULL,
    [ReferenceId] NVARCHAR(100) NOT NULL,
    [TransactionId] UNIQUEIDENTIFIER NULL,
    [Status] NVARCHAR(20) NOT NULL, -- success, failed
    [ErrorMessage] NVARCHAR(MAX) NULL,
    [Metadata] NVARCHAR(MAX) NULL, -- JSON
    [CreatedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    
    CONSTRAINT [FK_AccountOperationAudit_Accounts] 
        FOREIGN KEY ([AccountId]) REFERENCES [dbo].[Accounts]([AccountId]) ON DELETE NO ACTION
);

-- Create Index on AccountId for efficient audit queries
CREATE INDEX [IX_AccountOperationAudit_AccountId] 
    ON [dbo].[AccountOperationAudit]([AccountId]);

-- Create Index on ReferenceId for idempotency checks
CREATE UNIQUE INDEX [IX_AccountOperationAudit_ReferenceId] 
    ON [dbo].[AccountOperationAudit]([ReferenceId]);

-- Create Index on CreatedAt for time-based queries
CREATE INDEX [IX_AccountOperationAudit_CreatedAt] 
    ON [dbo].[AccountOperationAudit]([CreatedAt]);

GO

PRINT 'Migration completed successfully!';
PRINT 'Tables created:';
PRINT '  - Accounts';
PRINT '  - AccountOperationAudit';
PRINT 'Views created:';
PRINT '  - vw_AccountBalanceSummary';
PRINT 'Stored Procedures created:';
PRINT '  - sp_GetAccountWithLock';
PRINT 'Functions created:';
PRINT '  - fn_CalculateAvailableBalance';
PRINT 'Triggers created:';
PRINT '  - trg_Accounts_UpdateTimestamp';
