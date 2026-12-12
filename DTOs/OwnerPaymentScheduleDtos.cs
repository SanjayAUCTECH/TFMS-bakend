using Swashbuckle.AspNetCore.Annotations;
using System.ComponentModel.DataAnnotations;

namespace TFMS_software_api.DTOs;

// ══════════════════════════════════════════════════════════════════════════
// Master + Detail Request DTOs (Two-Table System)
// ══════════════════════════════════════════════════════════════════════════

public class CreateOwnerPaymentScheduleMasterRequest
{
    [SwaggerParameter("Owner ID", Required = true)]
    [Required(ErrorMessage = "Owner ID is required")]
    public int OwnerId { get; set; }
    
    [SwaggerParameter("Number of Alerts", Required = true)]
    [Required(ErrorMessage = "Number of alerts is required")]
    [Range(1, 50, ErrorMessage = "Number of alerts must be between 1 and 50")]
    public int NumberOfAlerts { get; set; }
    
    [SwaggerParameter("Alert Details (Array of alerts)", Required = true)]
    [Required(ErrorMessage = "Alert details are required")]
    [MinLength(1, ErrorMessage = "At least one alert is required")]
    public List<CreateOwnerPaymentScheduleDetailRequest> Alerts { get; set; } = new();
}

public class CreateOwnerPaymentScheduleDetailRequest
{
    [SwaggerParameter("Payment Amount", Required = true)]
    [Required(ErrorMessage = "Amount is required")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than 0")]
    public decimal Amount { get; set; }
    
    [SwaggerParameter("Payment Date", Required = true)]
    [Required(ErrorMessage = "Date is required")]
    public DateTime Date { get; set; }
    
    [SwaggerParameter("Payment Mode", Required = true)]
    [Required(ErrorMessage = "Payment mode is required")]
    public string PaymentMode { get; set; } = string.Empty;
    
    [SwaggerParameter("Account/Cheque Details")]
    public string? AccountDetails { get; set; }
    
    [SwaggerParameter("Remarks/Notes")]
    public string? Remarks { get; set; }
    
    [SwaggerParameter("Alert Days Before Payment (default: 7)")]
    public int AlertDaysBefore { get; set; } = 7;
}

// ══════════════════════════════════════════════════════════════════════════
// Legacy Single Request (Backward Compatibility)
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
// Master Response DTOs
// ══════════════════════════════════════════════════════════════════════════

public class OwnerPaymentScheduleMasterResponse
{
    public int OwnerPaymentScheduleMasterId { get; set; }
    public int OwnerId { get; set; }
    public int NumberOfAlerts { get; set; }
    public decimal TotalAmount { get; set; }
    public int ActiveAlerts { get; set; }
    public int InactiveAlerts { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    
    // Owner Details
    public string OwnerCode { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    
    // First alert preview (for list view)
    public DateTime? NextPaymentDate { get; set; }
    public string? PaymentMode { get; set; }
    public string? AccountDetails { get; set; }
    public string? Notes { get; set; }
    public bool? IsAlertEnabled { get; set; }
}

// New response format with owner details and alerts array separate
public class OwnerPaymentScheduleListItemResponse
{
    public int OwnerPaymentScheduleMasterId { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    
    // Owner Details Object
    public OwnerDetailsDto Owner { get; set; } = new();
    
    // Alerts Summary
    public int NumberOfAlerts { get; set; }
    public decimal TotalAmount { get; set; }
    public int ActiveAlerts { get; set; }
    public int InactiveAlerts { get; set; }
    
    // Alerts Array
    public List<AlertDetailDto> Alerts { get; set; } = new();
}

public class OwnerDetailsDto
{
    public int OwnerId { get; set; }
    public string OwnerCode { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

public class AlertDetailDto
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public DateTime NextPaymentDate { get; set; }
    public string PaymentMode { get; set; } = string.Empty;
    public string? AccountDetails { get; set; }
    public string? Notes { get; set; }
    public bool IsAlertEnabled { get; set; }
    public int AlertDaysBefore { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class OwnerPaymentScheduleMasterWithDetailsResponse
{
    public int OwnerPaymentScheduleMasterId { get; set; }
    public int OwnerId { get; set; }
    public int NumberOfAlerts { get; set; }
    public decimal TotalAmount { get; set; }
    public int ActiveAlerts { get; set; }
    public int InactiveAlerts { get; set; }
    public string Status { get; set; } = string.Empty;
    
    // Owner Details
    public string OwnerCode { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    
    // Detail alerts
    public List<OwnerPaymentScheduleDetailResponse> Alerts { get; set; } = new();
}

// ══════════════════════════════════════════════════════════════════════════
// Detail Response DTOs
// ══════════════════════════════════════════════════════════════════════════

public class OwnerPaymentScheduleDetailResponse
{
    public int Id { get; set; }
    public int? OwnerPaymentScheduleMasterId { get; set; }
    public int OwnerId { get; set; }
    public string ScheduleName { get; set; } = string.Empty;
    public string PaymentType { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string PaymentMode { get; set; } = string.Empty;
    public string? AccountDetails { get; set; }
    public DateTime NextPaymentDate { get; set; }
    public int AlertDaysBefore { get; set; }
    public bool IsAlertEnabled { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    
    // Owner Details
    public string OwnerCode { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    
    // Calculated
    public int DaysUntilPayment { get; set; }
}

// ══════════════════════════════════════════════════════════════════════════
// Legacy Response (Backward Compatibility)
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
