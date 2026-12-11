-- ══════════════════════════════════════════════════════════════════════════
-- Stored Procedure: Get Upcoming Payment Alerts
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
        
        -- Contract Details (if applicable)
        oc.Id AS OwnerContractId,
        oc.Code AS ContractCode,
        oc.MonthlyRent,
        
        -- Calculate days until payment
        DATEDIFF(DAY, @Today, ops.NextPaymentDate) AS DaysUntilPayment,
        
        -- Alert Priority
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
END;

-- ══════════════════════════════════════════════════════════════════════════
-- Stored Procedure: Get All Payment Schedules (Paginated)
-- ══════════════════════════════════════════════════════════════════════════

CREATE OR ALTER PROCEDURE sp_GetOwnerPaymentSchedules
    @OwnerId     INT = NULL,
    @Status      NVARCHAR(20) = NULL,
    @PageNumber  INT = 1,
    @PageSize    INT = 20,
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
        ops.Id,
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
        
        -- Owner Details
        o.Id AS OwnerId,
        o.Code AS OwnerCode,
        o.Name AS OwnerName,
        o.Contact AS Mobile,
        o.Email,
        
        -- Contract Details
        oc.Id AS OwnerContractId,
        oc.Code AS ContractCode,
        
        -- Days until payment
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
END;
