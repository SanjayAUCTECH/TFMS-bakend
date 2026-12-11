-- ══════════════════════════════════════════════════════════════════════════
-- Owner Payment Schedule Table
-- Stores scheduled payment alerts for owners/landlords
-- ══════════════════════════════════════════════════════════════════════════

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[OwnerPaymentSchedule]') AND type in (N'U'))
BEGIN
    CREATE TABLE OwnerPaymentSchedule (
        Id                  INT IDENTITY(1,1) PRIMARY KEY,
        
        -- Owner & Contract Reference
        OwnerId             INT NOT NULL,
        OwnerContractId     INT NULL,  -- optional: specific contract
        
        -- Schedule Details
        ScheduleName        NVARCHAR(200) NOT NULL,
        PaymentType         NVARCHAR(50) NOT NULL,  -- 'Monthly Rent', 'Security Deposit', 'Maintenance', 'Other'
        Amount              DECIMAL(18,2) NOT NULL,
        
        -- Payment Mode
        PaymentMode         NVARCHAR(50) NOT NULL,  -- 'Cash', 'Bank Transfer', 'Cheque', etc.
        AccountDetails      NVARCHAR(500) NULL,     -- Bank account, cheque details, etc.
        
        -- Schedule Configuration
        ScheduleType        NVARCHAR(20) NOT NULL,  -- 'OneTime', 'Recurring'
        RecurrencePattern   NVARCHAR(20) NULL,      -- 'Monthly', 'Quarterly', 'Yearly' (for Recurring)
        
        -- Dates
        StartDate           DATE NOT NULL,
        EndDate             DATE NULL,              -- for Recurring schedules
        NextPaymentDate     DATE NOT NULL,          -- automatically calculated
        LastPaymentDate     DATE NULL,              -- last payment made date
        
        -- Alert Settings
        AlertDaysBefore     INT NOT NULL DEFAULT 3, -- alert X days before payment
        IsAlertEnabled      BIT NOT NULL DEFAULT 1,
        
        -- Status
        Status              NVARCHAR(20) NOT NULL DEFAULT 'Active',  -- 'Active', 'Completed', 'Cancelled'
        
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

    -- Index for performance
    CREATE INDEX IX_OwnerPaymentSchedule_OwnerId ON OwnerPaymentSchedule(OwnerId);
    CREATE INDEX IX_OwnerPaymentSchedule_NextPaymentDate ON OwnerPaymentSchedule(NextPaymentDate);
    CREATE INDEX IX_OwnerPaymentSchedule_Status ON OwnerPaymentSchedule(Status);
    
    PRINT 'OwnerPaymentSchedule table created successfully!';
END
ELSE
BEGIN
    PRINT 'OwnerPaymentSchedule table already exists.';
END
