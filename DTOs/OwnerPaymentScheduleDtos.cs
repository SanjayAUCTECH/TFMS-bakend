using Swashbuckle.AspNetCore.Annotations;

namespace TFMS_software_api.DTOs;

// ══════════════════════════════════════════════════════════════════════════
// Request DTOs
// ══════════════════════════════════════════════════════════════════════════

public class CreateOwnerPaymentScheduleRequest
{
    [SwaggerParameter("Owner ID", Required = true)]
    public int OwnerId { get; set; }
    
    [SwaggerParameter("Owner Contract ID (optional)")]
    public int? OwnerContractId { get; set; }
    
    [SwaggerParameter("Schedule Name", Required = true)]
    public string ScheduleName { get; set; } = string.Empty;
    
    [SwaggerParameter("Payment Type (Monthly Rent, Security Deposit, Maintenance, Other)", Required = true)]
    public string PaymentType { get; set; } = string.Empty;
    
    [SwaggerParameter("Payment Amount", Required = true)]
    public decimal Amount { get; set; }
    
    [SwaggerParameter("Payment Mode (Cash, Bank Transfer, Cheque, etc.)", Required = true)]
    public string PaymentMode { get; set; } = string.Empty;
    
    [SwaggerParameter("Bank Account or Cheque Details")]
    public string? AccountDetails { get; set; }
    
    [SwaggerParameter("Schedule Type (OneTime, Recurring)", Required = true)]
    public string ScheduleType { get; set; } = "OneTime";
    
    [SwaggerParameter("Recurrence Pattern (Monthly, Quarterly, Yearly)")]
    public string? RecurrencePattern { get; set; }
    
    [SwaggerParameter("Start Date", Required = true)]
    public DateTime StartDate { get; set; }
    
    [SwaggerParameter("End Date (for Recurring schedules)")]
    public DateTime? EndDate { get; set; }
    
    [SwaggerParameter("Next Payment Date", Required = true)]
    public DateTime NextPaymentDate { get; set; }
    
    [SwaggerParameter("Alert Days Before Payment (default: 3)")]
    public int AlertDaysBefore { get; set; } = 3;
    
    [SwaggerParameter("Enable Alert (default: true)")]
    public bool IsAlertEnabled { get; set; } = true;
    
    [SwaggerParameter("Notes")]
    public string? Notes { get; set; }
}

public class UpdateOwnerPaymentScheduleRequest
{
    public string? ScheduleName { get; set; }
    public string? PaymentType { get; set; }
    public decimal? Amount { get; set; }
    public string? PaymentMode { get; set; }
    public string? AccountDetails { get; set; }
    public string? ScheduleType { get; set; }
    public string? RecurrencePattern { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public DateTime? NextPaymentDate { get; set; }
    public DateTime? LastPaymentDate { get; set; }
    public int? AlertDaysBefore { get; set; }
    public bool? IsAlertEnabled { get; set; }
    public string? Status { get; set; }
    public string? Notes { get; set; }
}

public class OwnerPaymentScheduleListRequest
{
    public int? OwnerId { get; set; }
    public string? Status { get; set; }
    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
    
    public int ResolvedPageNumber => PageNumber is > 0 ? PageNumber.Value : 1;
    public int ResolvedPageSize => PageSize is > 0 ? PageSize.Value : 20;
}

// ══════════════════════════════════════════════════════════════════════════
// Response DTOs
// ══════════════════════════════════════════════════════════════════════════

public class OwnerPaymentScheduleResponse
{
    public int Id { get; set; }
    public string ScheduleName { get; set; } = string.Empty;
    public string PaymentType { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string PaymentMode { get; set; } = string.Empty;
    public string? AccountDetails { get; set; }
    public string ScheduleType { get; set; } = string.Empty;
    public string? RecurrencePattern { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public DateTime NextPaymentDate { get; set; }
    public DateTime? LastPaymentDate { get; set; }
    public int AlertDaysBefore { get; set; }
    public bool IsAlertEnabled { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    
    // Owner Details
    public int OwnerId { get; set; }
    public string OwnerCode { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    
    // Contract Details
    public int? OwnerContractId { get; set; }
    public string? ContractCode { get; set; }
    
    // Calculated
    public int DaysUntilPayment { get; set; }
}

public class OwnerPaymentScheduleAlertResponse
{
    public int Id { get; set; }
    public string ScheduleName { get; set; } = string.Empty;
    public string PaymentType { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string PaymentMode { get; set; } = string.Empty;
    public DateTime NextPaymentDate { get; set; }
    public int AlertDaysBefore { get; set; }
    public string? Notes { get; set; }
    
    // Owner Details
    public int OwnerId { get; set; }
    public string OwnerCode { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    
    // Contract Details
    public int? OwnerContractId { get; set; }
    public string? ContractCode { get; set; }
    public decimal? MonthlyRent { get; set; }
    
    // Alert Info
    public int DaysUntilPayment { get; set; }
    public string Priority { get; set; } = string.Empty;  // High, Medium, Low
}

public class OwnerPaymentScheduleAlertsListResponse
{
    public List<OwnerPaymentScheduleAlertResponse> Alerts { get; set; } = new();
    public int TotalAlerts { get; set; }
    public decimal TotalAmount { get; set; }
}
