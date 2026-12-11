-- ══════════════════════════════════════════════════════════════════════════
-- OWNER PAYMENT SCHEDULE - DEPLOY TO TFMS_softwareDB1
-- Single file for table + stored procedures
-- ══════════════════════════════════════════════════════════════════════════

USE TFMS_softwareDB1;
GO

-- ══════════════════════════════════════════════════════════════════════════
-- 1. CREATE TABLE
-- ══════════════════════════════════════════════════════════════════════════

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[OwnerPaymentSchedule]') AND type in (N'U'))
BEGIN
    CREATE TABLE OwnerPaymentSchedule (
        Id                  INT IDENTITY(1,1) PRIMARY KEY,
        
        -- Owner & Contract Reference
        OwnerId             INT NOT NULL,
        OwnerContractId     INT NULL,
        
        -- Schedule Details
        ScheduleName        NVARCHAR(200) NOT NULL,
        PaymentType         NVARCHAR(50) NOT NULL,
        Amount              DECIMAL(18,2) NOT NULL,
        
        -- Payment Mode
        PaymentMode         NVARCHAR(50) NOT NULL,
        AccountDetails      NVARCHAR(500) NULL,
        
        -- Schedule Configuration
        ScheduleType        NVARCHAR(20) NOT NULL,
        RecurrencePattern   NVARCHAR(20) NULL,
        
        -- Dates
        StartDate           DATE NOT NULL,
        EndDate             DATE NULL,
        NextPaymentDate     DATE NOT NULL,
        LastPaymentDate     DATE NULL,
        
        -- Alert Settings
        AlertDaysBefore     INT NOT NULL DEFAULT 3,
        IsAlertEnabled      BIT NOT NULL DEFAULT 1,
        
        -- Status
        Status              NVARCHAR(20) NOT NULL DEFAULT 'Active',
        
        -- Notes
        Notes               NVARCHAR(1000) NULL,
        
        -- Audit
        CreatedBy           INT NULL,
        CreatedAt           DATETIME NOT NULL DEFAULT GETDATE(),
        UpdatedBy           INT NULL,
        UpdatedAt           DATETIME NULL,
        IsDeleted           BIT NOT NULL DEFAULT 0,
        
        -- Foreign Keys
        CONSTRAINT FK_OwnerPaymentSchedule_Owner 
            FOREIGN KEY (OwnerId) REFERENCES Owners(Id),
        CONSTRAINT FK_OwnerPaymentSchedule_OwnerContract 
            FOREIGN KEY (OwnerContractId) REFERENCES OwnerContracts(Id),
        CONSTRAINT FK_OwnerPaymentSchedule_CreatedBy 
            FOREIGN KEY (CreatedBy) REFERENCES AppUsers(Id),
        CONSTRAINT FK_OwnerPaymentSchedule_UpdatedBy 
            FOREIGN KEY (UpdatedBy) REFERENCES AppUsers(Id)
    );

    -- Indexes
    CREATE INDEX IX_OwnerPaymentSchedule_OwnerId ON OwnerPaymentSchedule(OwnerId);
    CREATE INDEX IX_OwnerPaymentSchedule_NextPaymentDate ON OwnerPaymentSchedule(NextPaymentDate);
    CREATE INDEX IX_OwnerPaymentSchedule_Status ON OwnerPaymentSchedule(Status);
    
    PRINT '✓ OwnerPaymentSchedule table created';
END
ELSE
BEGIN
    PRINT '✓ OwnerPaymentSchedule table already exists';
END
GO

-- ══════════════════════════════════════════════════════════════════════════
-- 2. STORED PROCEDURE: Get Alerts
-- ══════════════════════════════════════════════════════════════════════════

CREATE OR ALTER PROCEDURE sp_GetOwnerPaymentScheduleAlerts
    @DaysAhead INT = 7,
    @OwnerId   INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @Today DATE = CAST(GETDATE() AS DATE);
    DECLARE @AlertDate DATE = DATEADD(DAY, @DaysAhead, @Today);
    
    SELECT 
        ops.Id, 
        ops.ScheduleName, 
        ops.PaymentType, 
        ops.Amount, 
        ops.PaymentMode,
        ops.NextPaymentDate, 
        ops.AlertDaysBefore, 
        ops.Notes,
        
        -- Owner Details
        o.Id AS OwnerId, 
        o.Code AS OwnerCode, 
        o.Name AS OwnerName, 
        o.Contact AS Mobile, 
        o.Email,
        
        -- Contract Details
        oc.Id AS OwnerContractId, 
        oc.OcCode AS ContractCode, 
        oc.MonthlyRent,
        
        -- Calculated
        DATEDIFF(DAY, @Today, ops.NextPaymentDate) AS DaysUntilPayment,
        CASE 
            WHEN DATEDIFF(DAY, @Today, ops.NextPaymentDate) <= 1 THEN 'High'
            WHEN DATEDIFF(DAY, @Today, ops.NextPaymentDate) <= 3 THEN 'Medium'
            ELSE 'Low'
        END AS Priority
        
    FROM OwnerPaymentSchedule ops
    INNER JOIN Owners o ON o.Id = ops.OwnerId
    LEFT JOIN OwnerContracts oc ON oc.Id = ops.OwnerContractId
    
    WHERE ops.IsDeleted = 0
      AND ops.Status = 'Active'
      AND ops.IsAlertEnabled = 1
      AND ops.NextPaymentDate BETWEEN @Today AND @AlertDate
      AND (@OwnerId IS NULL OR ops.OwnerId = @OwnerId)
      
    ORDER BY ops.NextPaymentDate ASC, ops.Amount DESC;
END
GO

PRINT '✓ sp_GetOwnerPaymentScheduleAlerts created';
GO

-- ══════════════════════════════════════════════════════════════════════════
-- 3. STORED PROCEDURE: Get All Schedules (Paginated)
-- ══════════════════════════════════════════════════════════════════════════

CREATE OR ALTER PROCEDURE sp_GetOwnerPaymentSchedules
    @OwnerId      INT = NULL,
    @Status       NVARCHAR(20) = NULL,
    @PageNumber   INT = 1,
    @PageSize     INT = 20,
    @TotalRecords INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    
    -- Total count
    SELECT @TotalRecords = COUNT(*)
    FROM OwnerPaymentSchedule ops
    WHERE ops.IsDeleted = 0
      AND (@OwnerId IS NULL OR ops.OwnerId = @OwnerId)
      AND (@Status IS NULL OR ops.Status = @Status);
    
    -- Paginated results
    SELECT 
        ops.*,
        o.Code AS OwnerCode, 
        o.Name AS OwnerName, 
        o.Contact AS Mobile, 
        o.Email,
        oc.Id AS OwnerContractId, 
        oc.OcCode AS ContractCode,
        DATEDIFF(DAY, CAST(GETDATE() AS DATE), ops.NextPaymentDate) AS DaysUntilPayment
        
    FROM OwnerPaymentSchedule ops
    INNER JOIN Owners o ON o.Id = ops.OwnerId
    LEFT JOIN OwnerContracts oc ON oc.Id = ops.OwnerContractId
    
    WHERE ops.IsDeleted = 0
      AND (@OwnerId IS NULL OR ops.OwnerId = @OwnerId)
      AND (@Status IS NULL OR ops.Status = @Status)
      
    ORDER BY ops.NextPaymentDate ASC
    OFFSET (@PageNumber - 1) * @PageSize ROWS
    FETCH NEXT @PageSize ROWS ONLY;
END
GO

PRINT '✓ sp_GetOwnerPaymentSchedules created';
GO

PRINT '';
PRINT '════════════════════════════════════════════════════════════';
PRINT '   Owner Payment Schedule System - Installation Complete!';
PRINT '════════════════════════════════════════════════════════════';
PRINT '✓ Table: OwnerPaymentSchedule';
PRINT '✓ Procedure: sp_GetOwnerPaymentScheduleAlerts';
PRINT '✓ Procedure: sp_GetOwnerPaymentSchedules';
PRINT '════════════════════════════════════════════════════════════';
