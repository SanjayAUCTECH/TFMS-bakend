-- ══════════════════════════════════════════════════════════════════════════
-- OWNER PAYMENT SCHEDULE - TWO TABLE SYSTEM (MASTER + DETAILS)
-- UI Requirements:
--   1. OwnerPaymentScheduleMaster: Owner + No. of Alerts (1 record per form submission)
--   2. OwnerPaymentSchedule: Individual alert details (multiple records linked to master)
-- ══════════════════════════════════════════════════════════════════════════

USE TFMS_TestSoftwareDB;
GO

-- ══════════════════════════════════════════════════════════════════════════
-- DROP EXISTING CONSTRAINTS (if upgrading from single table)
-- ══════════════════════════════════════════════════════════════════════════

IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_OwnerPaymentSchedule_Owner')
    ALTER TABLE OwnerPaymentSchedule DROP CONSTRAINT FK_OwnerPaymentSchedule_Owner;

IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_OwnerPaymentSchedule_OwnerContract')
    ALTER TABLE OwnerPaymentSchedule DROP CONSTRAINT FK_OwnerPaymentSchedule_OwnerContract;

IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_OwnerPaymentSchedule_CreatedBy')
    ALTER TABLE OwnerPaymentSchedule DROP CONSTRAINT FK_OwnerPaymentSchedule_CreatedBy;

IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_OwnerPaymentSchedule_UpdatedBy')
    ALTER TABLE OwnerPaymentSchedule DROP CONSTRAINT FK_OwnerPaymentSchedule_UpdatedBy;

-- ══════════════════════════════════════════════════════════════════════════
-- 1. CREATE MASTER TABLE
-- ══════════════════════════════════════════════════════════════════════════

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[OwnerPaymentScheduleMaster]') AND type in (N'U'))
BEGIN
    CREATE TABLE OwnerPaymentScheduleMaster (
        -- Primary Key
        OwnerPaymentScheduleMasterId    INT IDENTITY(1,1) PRIMARY KEY,
        
        -- Owner Reference
        OwnerId                         INT NOT NULL,
        
        -- Alert Configuration
        NumberOfAlerts                  INT NOT NULL DEFAULT 1,
        
        -- Calculated Fields (auto-updated by trigger/procedure)
        TotalAmount                     DECIMAL(18,2) DEFAULT 0,
        ActiveAlerts                    INT DEFAULT 0,
        InactiveAlerts                  INT DEFAULT 0,
        
        -- Status
        Status                          NVARCHAR(20) NOT NULL DEFAULT 'Active',
        
        -- Audit
        CreatedBy                       INT NULL,
        CreatedAt                       DATETIME NOT NULL DEFAULT GETDATE(),
        UpdatedBy                       INT NULL,
        UpdatedAt                       DATETIME NULL,
        IsDeleted                       BIT NOT NULL DEFAULT 0,
        
        -- Foreign Keys
        CONSTRAINT FK_OwnerPaymentScheduleMaster_Owner 
            FOREIGN KEY (OwnerId) REFERENCES Owners(Id),
        CONSTRAINT FK_OwnerPaymentScheduleMaster_CreatedBy 
            FOREIGN KEY (CreatedBy) REFERENCES AppUsers(Id),
        CONSTRAINT FK_OwnerPaymentScheduleMaster_UpdatedBy 
            FOREIGN KEY (UpdatedBy) REFERENCES AppUsers(Id)
    );

    -- Indexes
    CREATE INDEX IX_OwnerPaymentScheduleMaster_OwnerId ON OwnerPaymentScheduleMaster(OwnerId);
    CREATE INDEX IX_OwnerPaymentScheduleMaster_Status ON OwnerPaymentScheduleMaster(Status);
    
    PRINT '✓ OwnerPaymentScheduleMaster table created';
END
ELSE
BEGIN
    PRINT '✓ OwnerPaymentScheduleMaster table already exists';
END
GO

-- ══════════════════════════════════════════════════════════════════════════
-- 2. ALTER DETAIL TABLE (Add MasterId column)
-- ══════════════════════════════════════════════════════════════════════════

-- Check if OwnerPaymentSchedule exists, if not create it
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[OwnerPaymentSchedule]') AND type in (N'U'))
BEGIN
    CREATE TABLE OwnerPaymentSchedule (
        Id                              INT IDENTITY(1,1) PRIMARY KEY,
        
        -- Master Reference
        OwnerPaymentScheduleMasterId    INT NULL,
        
        -- Owner & Contract Reference
        OwnerId                         INT NOT NULL,
        OwnerContractId                 INT NULL,
        
        -- Schedule Details
        ScheduleName                    NVARCHAR(200) NOT NULL,
        PaymentType                     NVARCHAR(50) NOT NULL,
        Amount                          DECIMAL(18,2) NOT NULL,
        
        -- Payment Mode
        PaymentMode                     NVARCHAR(50) NOT NULL,
        AccountDetails                  NVARCHAR(500) NULL,
        
        -- Schedule Configuration
        ScheduleType                    NVARCHAR(20) NOT NULL,
        RecurrencePattern               NVARCHAR(20) NULL,
        
        -- Dates
        StartDate                       DATE NOT NULL,
        EndDate                         DATE NULL,
        NextPaymentDate                 DATE NOT NULL,
        LastPaymentDate                 DATE NULL,
        
        -- Alert Settings
        AlertDaysBefore                 INT NOT NULL DEFAULT 3,
        IsAlertEnabled                  BIT NOT NULL DEFAULT 1,
        
        -- Status
        Status                          NVARCHAR(20) NOT NULL DEFAULT 'Active',
        
        -- Notes
        Notes                           NVARCHAR(1000) NULL,
        
        -- Audit
        CreatedBy                       INT NULL,
        CreatedAt                       DATETIME NOT NULL DEFAULT GETDATE(),
        UpdatedBy                       INT NULL,
        UpdatedAt                       DATETIME NULL,
        IsDeleted                       BIT NOT NULL DEFAULT 0
    );
    
    PRINT '✓ OwnerPaymentSchedule table created';
END
ELSE
BEGIN
    -- Add OwnerPaymentScheduleMasterId column if it doesn't exist
    IF NOT EXISTS (SELECT * FROM sys.columns 
                   WHERE object_id = OBJECT_ID('OwnerPaymentSchedule') 
                   AND name = 'OwnerPaymentScheduleMasterId')
    BEGIN
        ALTER TABLE OwnerPaymentSchedule 
        ADD OwnerPaymentScheduleMasterId INT NULL;
        
        PRINT '✓ Added OwnerPaymentScheduleMasterId column to OwnerPaymentSchedule';
    END
    ELSE
    BEGIN
        PRINT '✓ OwnerPaymentScheduleMasterId column already exists';
    END
END
GO

-- ══════════════════════════════════════════════════════════════════════════
-- 3. ADD FOREIGN KEY CONSTRAINTS
-- ══════════════════════════════════════════════════════════════════════════

-- Master → Detail FK
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_OwnerPaymentSchedule_Master')
BEGIN
    ALTER TABLE OwnerPaymentSchedule
    ADD CONSTRAINT FK_OwnerPaymentSchedule_Master 
        FOREIGN KEY (OwnerPaymentScheduleMasterId) 
        REFERENCES OwnerPaymentScheduleMaster(OwnerPaymentScheduleMasterId)
        ON DELETE CASCADE;
    
    PRINT '✓ FK_OwnerPaymentSchedule_Master constraint created';
END
GO

-- Other FKs
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_OwnerPaymentSchedule_Owner')
BEGIN
    ALTER TABLE OwnerPaymentSchedule
    ADD CONSTRAINT FK_OwnerPaymentSchedule_Owner 
        FOREIGN KEY (OwnerId) REFERENCES Owners(Id);
    
    PRINT '✓ FK_OwnerPaymentSchedule_Owner constraint created';
END
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_OwnerPaymentSchedule_OwnerContract')
BEGIN
    ALTER TABLE OwnerPaymentSchedule
    ADD CONSTRAINT FK_OwnerPaymentSchedule_OwnerContract 
        FOREIGN KEY (OwnerContractId) REFERENCES OwnerContracts(Id);
    
    PRINT '✓ FK_OwnerPaymentSchedule_OwnerContract constraint created';
END
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_OwnerPaymentSchedule_CreatedBy')
BEGIN
    ALTER TABLE OwnerPaymentSchedule
    ADD CONSTRAINT FK_OwnerPaymentSchedule_CreatedBy 
        FOREIGN KEY (CreatedBy) REFERENCES AppUsers(Id);
    
    PRINT '✓ FK_OwnerPaymentSchedule_CreatedBy constraint created';
END
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_OwnerPaymentSchedule_UpdatedBy')
BEGIN
    ALTER TABLE OwnerPaymentSchedule
    ADD CONSTRAINT FK_OwnerPaymentSchedule_UpdatedBy 
        FOREIGN KEY (UpdatedBy) REFERENCES AppUsers(Id);
    
    PRINT '✓ FK_OwnerPaymentSchedule_UpdatedBy constraint created';
END
GO

-- ══════════════════════════════════════════════════════════════════════════
-- 4. CREATE INDEXES
-- ══════════════════════════════════════════════════════════════════════════

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_OwnerPaymentSchedule_MasterId' AND object_id = OBJECT_ID('OwnerPaymentSchedule'))
BEGIN
    CREATE INDEX IX_OwnerPaymentSchedule_MasterId ON OwnerPaymentSchedule(OwnerPaymentScheduleMasterId);
    PRINT '✓ Index IX_OwnerPaymentSchedule_MasterId created';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_OwnerPaymentSchedule_OwnerId' AND object_id = OBJECT_ID('OwnerPaymentSchedule'))
BEGIN
    CREATE INDEX IX_OwnerPaymentSchedule_OwnerId ON OwnerPaymentSchedule(OwnerId);
    PRINT '✓ Index IX_OwnerPaymentSchedule_OwnerId created';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_OwnerPaymentSchedule_NextPaymentDate' AND object_id = OBJECT_ID('OwnerPaymentSchedule'))
BEGIN
    CREATE INDEX IX_OwnerPaymentSchedule_NextPaymentDate ON OwnerPaymentSchedule(NextPaymentDate);
    PRINT '✓ Index IX_OwnerPaymentSchedule_NextPaymentDate created';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_OwnerPaymentSchedule_Status' AND object_id = OBJECT_ID('OwnerPaymentSchedule'))
BEGIN
    CREATE INDEX IX_OwnerPaymentSchedule_Status ON OwnerPaymentSchedule(Status);
    PRINT '✓ Index IX_OwnerPaymentSchedule_Status created';
END
GO

-- ══════════════════════════════════════════════════════════════════════════
-- 5. STORED PROCEDURE: Update Master Statistics
-- ══════════════════════════════════════════════════════════════════════════

CREATE OR ALTER PROCEDURE sp_UpdateOwnerPaymentScheduleMasterStats
    @MasterId INT
AS
BEGIN
    SET NOCOUNT ON;
    
    UPDATE OwnerPaymentScheduleMaster
    SET 
        NumberOfAlerts = (
            SELECT COUNT(*) 
            FROM OwnerPaymentSchedule 
            WHERE OwnerPaymentScheduleMasterId = @MasterId 
              AND IsDeleted = 0
        ),
        TotalAmount = ISNULL((
            SELECT SUM(Amount) 
            FROM OwnerPaymentSchedule 
            WHERE OwnerPaymentScheduleMasterId = @MasterId 
              AND IsDeleted = 0
        ), 0),
        ActiveAlerts = (
            SELECT COUNT(*) 
            FROM OwnerPaymentSchedule 
            WHERE OwnerPaymentScheduleMasterId = @MasterId 
              AND IsDeleted = 0 
              AND Status = 'Active'
        ),
        InactiveAlerts = (
            SELECT COUNT(*) 
            FROM OwnerPaymentSchedule 
            WHERE OwnerPaymentScheduleMasterId = @MasterId 
              AND IsDeleted = 0 
              AND Status = 'Inactive'
        ),
        UpdatedAt = GETDATE()
    WHERE OwnerPaymentScheduleMasterId = @MasterId;
END
GO

PRINT '✓ sp_UpdateOwnerPaymentScheduleMasterStats created';
GO

-- ══════════════════════════════════════════════════════════════════════════
-- 6. STORED PROCEDURE: Get Master List with Statistics
-- ══════════════════════════════════════════════════════════════════════════

CREATE OR ALTER PROCEDURE sp_GetOwnerPaymentScheduleMasters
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
    FROM OwnerPaymentScheduleMaster m
    WHERE m.IsDeleted = 0
      AND (@OwnerId IS NULL OR m.OwnerId = @OwnerId)
      AND (@Status IS NULL OR m.Status = @Status);
    
    -- Paginated results with owner details
    SELECT 
        m.OwnerPaymentScheduleMasterId,
        m.OwnerId,
        m.NumberOfAlerts,
        m.TotalAmount,
        m.ActiveAlerts,
        m.InactiveAlerts,
        m.Status,
        m.CreatedAt,
        m.UpdatedAt,
        
        -- Owner Details
        o.Code AS OwnerCode,
        o.Name AS OwnerName,
        o.Contact AS Mobile,
        o.Email
        
    FROM OwnerPaymentScheduleMaster m
    INNER JOIN Owners o ON o.Id = m.OwnerId
    
    WHERE m.IsDeleted = 0
      AND (@OwnerId IS NULL OR m.OwnerId = @OwnerId)
      AND (@Status IS NULL OR m.Status = @Status)
      
    ORDER BY m.CreatedAt DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS
    FETCH NEXT @PageSize ROWS ONLY;
END
GO

PRINT '✓ sp_GetOwnerPaymentScheduleMasters created';
GO

-- ══════════════════════════════════════════════════════════════════════════
-- 7. STORED PROCEDURE: Get Detail Alerts by MasterId
-- ══════════════════════════════════════════════════════════════════════════

CREATE OR ALTER PROCEDURE sp_GetOwnerPaymentScheduleDetailsByMaster
    @MasterId INT
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        ops.Id,
        ops.OwnerPaymentScheduleMasterId,
        ops.OwnerId,
        ops.ScheduleName,
        ops.PaymentType,
        ops.Amount,
        ops.PaymentMode,
        ops.AccountDetails,
        ops.ScheduleType,
        ops.RecurrencePattern,
        ops.StartDate,
        ops.EndDate,
        ops.NextPaymentDate,
        ops.LastPaymentDate,
        ops.AlertDaysBefore,
        ops.IsAlertEnabled,
        ops.Status,
        ops.Notes,
        ops.CreatedAt,
        ops.UpdatedAt,
        
        -- Owner Details
        o.Code AS OwnerCode,
        o.Name AS OwnerName,
        o.Contact AS Mobile,
        o.Email,
        
        -- Contract Details
        oc.Id AS OwnerContractId,
        oc.OcCode AS ContractCode,
        
        -- Days until payment
        DATEDIFF(DAY, CAST(GETDATE() AS DATE), ops.NextPaymentDate) AS DaysUntilPayment
        
    FROM OwnerPaymentSchedule ops
    INNER JOIN Owners o ON o.Id = ops.OwnerId
    LEFT JOIN OwnerContracts oc ON oc.Id = ops.OwnerContractId
    
    WHERE ops.IsDeleted = 0
      AND ops.OwnerPaymentScheduleMasterId = @MasterId
      
    ORDER BY ops.NextPaymentDate ASC;
END
GO

PRINT '✓ sp_GetOwnerPaymentScheduleDetailsByMaster created';
GO

-- ══════════════════════════════════════════════════════════════════════════
-- 8. STORED PROCEDURE: Get All Alerts (Flattened for List View)
-- ══════════════════════════════════════════════════════════════════════════

CREATE OR ALTER PROCEDURE sp_GetOwnerPaymentScheduleAlertsList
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
    FROM OwnerPaymentScheduleMaster m
    WHERE m.IsDeleted = 0
      AND (@OwnerId IS NULL OR m.OwnerId = @OwnerId)
      AND (@Status IS NULL OR m.Status = @Status);
    
    -- Paginated results - Show one row per master (grouped view)
    SELECT 
        m.OwnerPaymentScheduleMasterId AS Id,
        m.OwnerId,
        m.NumberOfAlerts,
        m.TotalAmount AS Amount,
        m.Status,
        
        -- Owner Details
        o.Code AS OwnerCode,
        o.Name AS OwnerName,
        o.Contact AS Mobile,
        o.Email,
        
        -- Get first alert details for preview
        (SELECT TOP 1 NextPaymentDate 
         FROM OwnerPaymentSchedule 
         WHERE OwnerPaymentScheduleMasterId = m.OwnerPaymentScheduleMasterId 
           AND IsDeleted = 0 
         ORDER BY NextPaymentDate ASC) AS NextPaymentDate,
        
        (SELECT TOP 1 PaymentMode 
         FROM OwnerPaymentSchedule 
         WHERE OwnerPaymentScheduleMasterId = m.OwnerPaymentScheduleMasterId 
           AND IsDeleted = 0 
         ORDER BY NextPaymentDate ASC) AS PaymentMode,
        
        (SELECT TOP 1 AccountDetails 
         FROM OwnerPaymentSchedule 
         WHERE OwnerPaymentScheduleMasterId = m.OwnerPaymentScheduleMasterId 
           AND IsDeleted = 0 
         ORDER BY NextPaymentDate ASC) AS AccountDetails,
        
        (SELECT TOP 1 Notes 
         FROM OwnerPaymentSchedule 
         WHERE OwnerPaymentScheduleMasterId = m.OwnerPaymentScheduleMasterId 
           AND IsDeleted = 0 
         ORDER BY NextPaymentDate ASC) AS Notes,
        
        (SELECT TOP 1 IsAlertEnabled 
         FROM OwnerPaymentSchedule 
         WHERE OwnerPaymentScheduleMasterId = m.OwnerPaymentScheduleMasterId 
           AND IsDeleted = 0 
         ORDER BY NextPaymentDate ASC) AS IsAlertEnabled,
        
        m.CreatedAt
        
    FROM OwnerPaymentScheduleMaster m
    INNER JOIN Owners o ON o.Id = m.OwnerId
    
    WHERE m.IsDeleted = 0
      AND (@OwnerId IS NULL OR m.OwnerId = @OwnerId)
      AND (@Status IS NULL OR m.Status = @Status)
      
    ORDER BY m.CreatedAt DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS
    FETCH NEXT @PageSize ROWS ONLY;
END
GO

PRINT '✓ sp_GetOwnerPaymentScheduleAlertsList created';
GO

-- ══════════════════════════════════════════════════════════════════════════
-- 9. STORED PROCEDURE: Get Upcoming Alerts (For Dashboard/Notifications)
-- ══════════════════════════════════════════════════════════════════════════

CREATE OR ALTER PROCEDURE sp_GetOwnerPaymentScheduleUpcomingAlerts
    @DaysAhead INT = 7,
    @OwnerId   INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @Today DATE = CAST(GETDATE() AS DATE);
    DECLARE @AlertDate DATE = DATEADD(DAY, @DaysAhead, @Today);
    
    SELECT 
        ops.Id,
        ops.OwnerPaymentScheduleMasterId,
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
        
        -- Calculate days until payment
        DATEDIFF(DAY, @Today, ops.NextPaymentDate) AS DaysUntilPayment,
        
        -- Alert Priority
        CASE 
            WHEN DATEDIFF(DAY, @Today, ops.NextPaymentDate) <= 1 THEN 'High'
            WHEN DATEDIFF(DAY, @Today, ops.NextPaymentDate) <= 3 THEN 'Medium'
            ELSE 'Low'
        END AS Priority,
        
        -- Master details
        m.NumberOfAlerts,
        m.TotalAmount AS MasterTotalAmount
        
    FROM OwnerPaymentSchedule ops
    INNER JOIN OwnerPaymentScheduleMaster m ON m.OwnerPaymentScheduleMasterId = ops.OwnerPaymentScheduleMasterId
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

PRINT '✓ sp_GetOwnerPaymentScheduleUpcomingAlerts created';
GO

-- ══════════════════════════════════════════════════════════════════════════
-- INSTALLATION COMPLETE
-- ══════════════════════════════════════════════════════════════════════════

PRINT '';
PRINT '════════════════════════════════════════════════════════════════════';
PRINT '   Owner Payment Schedule - Two Table System Installation Complete!';
PRINT '════════════════════════════════════════════════════════════════════';
PRINT '';
PRINT '📋 TABLES:';
PRINT '  ✓ OwnerPaymentScheduleMaster (Master records)';
PRINT '  ✓ OwnerPaymentSchedule (Detail alerts with MasterId FK)';
PRINT '';
PRINT '⚙️  STORED PROCEDURES:';
PRINT '  ✓ sp_UpdateOwnerPaymentScheduleMasterStats';
PRINT '  ✓ sp_GetOwnerPaymentScheduleMasters';
PRINT '  ✓ sp_GetOwnerPaymentScheduleDetailsByMaster';
PRINT '  ✓ sp_GetOwnerPaymentScheduleAlertsList';
PRINT '  ✓ sp_GetOwnerPaymentScheduleUpcomingAlerts';
PRINT '';
PRINT '════════════════════════════════════════════════════════════════════';
PRINT '';
PRINT '📝 USAGE EXAMPLES:';
PRINT '';
PRINT '-- Get master list:';
PRINT 'DECLARE @Total INT;';
PRINT 'EXEC sp_GetOwnerPaymentScheduleMasters @PageNumber=1, @PageSize=10, @TotalRecords=@Total OUTPUT;';
PRINT '';
PRINT '-- Get alerts for specific master:';
PRINT 'EXEC sp_GetOwnerPaymentScheduleDetailsByMaster @MasterId=1;';
PRINT '';
PRINT '-- Get upcoming alerts:';
PRINT 'EXEC sp_GetOwnerPaymentScheduleUpcomingAlerts @DaysAhead=7;';
PRINT '';
PRINT '════════════════════════════════════════════════════════════════════';
