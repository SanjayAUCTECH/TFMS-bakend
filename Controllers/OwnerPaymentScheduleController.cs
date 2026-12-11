using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Security.Claims;
using TFMS_software_api.Common;
using TFMS_software_api.DTOs;
using TFMS_software_api.Repositories;
using TFMS_software_api.Services;

namespace TFMS_software_api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OwnerPaymentScheduleController : ControllerBase
{
    private readonly IDbConnectionFactory _factory;
    private readonly IActivityLogService _activityLog;

    public OwnerPaymentScheduleController(IDbConnectionFactory factory, IActivityLogService activityLog)
    {
        _factory = factory;
        _activityLog = activityLog;
    }

    private int CurrentUserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    private string CurrentUserName => User.FindFirstValue(ClaimTypes.Name) ?? "System";
    private string CurrentUserRole => User.FindFirstValue(ClaimTypes.Role) ?? "";
    private string ClientIp => HttpContext?.Connection?.RemoteIpAddress?.ToString() ?? "";
    private string ClientAgent => Request?.Headers["User-Agent"].ToString() ?? "";

    private Task Log(string activityType, string module, string action, string entityId = "", string entityType = "")
    {
        return _activityLog.LogAsync(activityType, module, action, entityId, entityType, null, null,
            CurrentUserId, CurrentUserName, CurrentUserRole, ClientIp, ClientAgent, "Success", null);
    }

    // ══════════════════════════════════════════════════════════════════════════
    // GET api/OwnerPaymentSchedule
    // List all payment schedules with pagination
    // ══════════════════════════════════════════════════════════════════════════
    [HttpGet]
    public async Task<IActionResult> GetSchedules([FromQuery] OwnerPaymentScheduleListRequest request)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        await using var cmd = new SqlCommand("sp_GetOwnerPaymentSchedules", conn)
        {
            CommandType = CommandType.StoredProcedure
        };

        cmd.Parameters.AddWithValue("@OwnerId", (object?)request.OwnerId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Status", (object?)request.Status ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@PageNumber", request.ResolvedPageNumber);
        cmd.Parameters.AddWithValue("@PageSize", request.ResolvedPageSize);

        var totalParam = new SqlParameter("@TotalRecords", SqlDbType.Int)
            { Direction = ParameterDirection.Output };
        cmd.Parameters.Add(totalParam);

        var schedules = new List<OwnerPaymentScheduleResponse>();

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            schedules.Add(new OwnerPaymentScheduleResponse
            {
                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                ScheduleName = GetString(reader, "ScheduleName"),
                PaymentType = GetString(reader, "PaymentType"),
                Amount = GetDecimal(reader, "Amount"),
                PaymentMode = GetString(reader, "PaymentMode"),
                AccountDetails = GetStringOrNull(reader, "AccountDetails"),
                ScheduleType = GetString(reader, "ScheduleType"),
                RecurrencePattern = GetStringOrNull(reader, "RecurrencePattern"),
                StartDate = GetDateTime(reader, "StartDate"),
                EndDate = GetDateTimeOrNull(reader, "EndDate"),
                NextPaymentDate = GetDateTime(reader, "NextPaymentDate"),
                LastPaymentDate = GetDateTimeOrNull(reader, "LastPaymentDate"),
                AlertDaysBefore = GetInt(reader, "AlertDaysBefore"),
                IsAlertEnabled = GetBool(reader, "IsAlertEnabled"),
                Status = GetString(reader, "Status"),
                Notes = GetStringOrNull(reader, "Notes"),
                CreatedAt = GetDateTime(reader, "CreatedAt"),
                OwnerId = GetInt(reader, "OwnerId"),
                OwnerCode = GetString(reader, "OwnerCode"),
                OwnerName = GetString(reader, "OwnerName"),
                Mobile = GetString(reader, "Mobile"),
                Email = GetString(reader, "Email"),
                OwnerContractId = GetIntOrNull(reader, "OwnerContractId"),
                ContractCode = GetStringOrNull(reader, "ContractCode"),
                DaysUntilPayment = GetInt(reader, "DaysUntilPayment")
            });
        }
        await reader.CloseAsync();

        int totalRecords = totalParam.Value == DBNull.Value ? 0 : (int)totalParam.Value;

        return Ok(ApiResponse<List<OwnerPaymentScheduleResponse>>.Ok(
            schedules,
            $"Retrieved {schedules.Count} payment schedule(s).",
            PaginationHelper.Build(totalRecords, request.ResolvedPageNumber, request.ResolvedPageSize)));
    }

    // ══════════════════════════════════════════════════════════════════════════
    // GET api/OwnerPaymentSchedule/alerts
    // Get upcoming payment alerts
    // ══════════════════════════════════════════════════════════════════════════
    [HttpGet("alerts")]
    public async Task<IActionResult> GetAlerts([FromQuery] int daysAhead = 7, [FromQuery] int? ownerId = null)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        await using var cmd = new SqlCommand("sp_GetOwnerPaymentScheduleAlerts", conn)
        {
            CommandType = CommandType.StoredProcedure
        };

        cmd.Parameters.AddWithValue("@DaysAhead", daysAhead);
        cmd.Parameters.AddWithValue("@OwnerId", (object?)ownerId ?? DBNull.Value);

        var alerts = new List<OwnerPaymentScheduleAlertResponse>();

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            alerts.Add(new OwnerPaymentScheduleAlertResponse
            {
                Id = GetInt(reader, "Id"),
                ScheduleName = GetString(reader, "ScheduleName"),
                PaymentType = GetString(reader, "PaymentType"),
                Amount = GetDecimal(reader, "Amount"),
                PaymentMode = GetString(reader, "PaymentMode"),
                NextPaymentDate = GetDateTime(reader, "NextPaymentDate"),
                AlertDaysBefore = GetInt(reader, "AlertDaysBefore"),
                Notes = GetStringOrNull(reader, "Notes"),
                OwnerId = GetInt(reader, "OwnerId"),
                OwnerCode = GetString(reader, "OwnerCode"),
                OwnerName = GetString(reader, "OwnerName"),
                Mobile = GetString(reader, "Mobile"),
                Email = GetString(reader, "Email"),
                OwnerContractId = GetIntOrNull(reader, "OwnerContractId"),
                ContractCode = GetStringOrNull(reader, "ContractCode"),
                MonthlyRent = GetDecimalOrNull(reader, "MonthlyRent"),
                DaysUntilPayment = GetInt(reader, "DaysUntilPayment"),
                Priority = GetString(reader, "Priority")
            });
        }

        var response = new OwnerPaymentScheduleAlertsListResponse
        {
            Alerts = alerts,
            TotalAlerts = alerts.Count,
            TotalAmount = alerts.Sum(a => a.Amount)
        };

        return Ok(ApiResponse<OwnerPaymentScheduleAlertsListResponse>.Ok(
            response,
            $"Found {alerts.Count} upcoming payment alert(s)."));
    }

    // ══════════════════════════════════════════════════════════════════════════
    // GET api/OwnerPaymentSchedule/{id}
    // Get single schedule by ID
    // ══════════════════════════════════════════════════════════════════════════
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        await using var cmd = new SqlCommand(@"
            SELECT ops.*, 
                   o.Code AS OwnerCode, o.Name AS OwnerName, o.Contact AS Mobile, o.Email,
                   oc.Code AS ContractCode
            FROM OwnerPaymentSchedule ops
            INNER JOIN Owners o ON o.Id = ops.OwnerId
            LEFT JOIN OwnerContracts oc ON oc.Id = ops.OwnerContractId
            WHERE ops.Id = @Id AND ops.IsDeleted = 0", conn);

        cmd.Parameters.AddWithValue("@Id", id);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return NotFound(ApiResponse<object>.Fail($"Payment schedule with ID {id} not found."));

        var schedule = new OwnerPaymentScheduleResponse
        {
            Id = reader.GetInt32(reader.GetOrdinal("Id")),
            ScheduleName = GetString(reader, "ScheduleName"),
            PaymentType = GetString(reader, "PaymentType"),
            Amount = GetDecimal(reader, "Amount"),
            PaymentMode = GetString(reader, "PaymentMode"),
            AccountDetails = GetStringOrNull(reader, "AccountDetails"),
            ScheduleType = GetString(reader, "ScheduleType"),
            RecurrencePattern = GetStringOrNull(reader, "RecurrencePattern"),
            StartDate = GetDateTime(reader, "StartDate"),
            EndDate = GetDateTimeOrNull(reader, "EndDate"),
            NextPaymentDate = GetDateTime(reader, "NextPaymentDate"),
            LastPaymentDate = GetDateTimeOrNull(reader, "LastPaymentDate"),
            AlertDaysBefore = GetInt(reader, "AlertDaysBefore"),
            IsAlertEnabled = GetBool(reader, "IsAlertEnabled"),
            Status = GetString(reader, "Status"),
            Notes = GetStringOrNull(reader, "Notes"),
            CreatedAt = GetDateTime(reader, "CreatedAt"),
            OwnerId = GetInt(reader, "OwnerId"),
            OwnerCode = GetString(reader, "OwnerCode"),
            OwnerName = GetString(reader, "OwnerName"),
            Mobile = GetString(reader, "Mobile"),
            Email = GetString(reader, "Email"),
            OwnerContractId = GetIntOrNull(reader, "OwnerContractId"),
            ContractCode = GetStringOrNull(reader, "ContractCode")
        };

        return Ok(ApiResponse<OwnerPaymentScheduleResponse>.Ok(schedule, "Payment schedule retrieved successfully."));
    }

    // ══════════════════════════════════════════════════════════════════════════
    // POST api/OwnerPaymentSchedule
    // Create new payment schedule
    // ══════════════════════════════════════════════════════════════════════════
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateOwnerPaymentScheduleRequest request)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        await using var cmd = new SqlCommand(@"
            INSERT INTO OwnerPaymentSchedule 
                (OwnerId, OwnerContractId, ScheduleName, PaymentType, Amount, PaymentMode, AccountDetails,
                 ScheduleType, RecurrencePattern, StartDate, EndDate, NextPaymentDate, 
                 AlertDaysBefore, IsAlertEnabled, Status, Notes, CreatedBy)
            VALUES 
                (@OwnerId, @OwnerContractId, @ScheduleName, @PaymentType, @Amount, @PaymentMode, @AccountDetails,
                 @ScheduleType, @RecurrencePattern, @StartDate, @EndDate, @NextPaymentDate,
                 @AlertDaysBefore, @IsAlertEnabled, 'Active', @Notes, @CreatedBy);
            SELECT CAST(SCOPE_IDENTITY() AS INT);", conn);

        cmd.Parameters.AddWithValue("@OwnerId", request.OwnerId);
        cmd.Parameters.AddWithValue("@OwnerContractId", (object?)request.OwnerContractId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ScheduleName", request.ScheduleName);
        cmd.Parameters.AddWithValue("@PaymentType", request.PaymentType);
        cmd.Parameters.AddWithValue("@Amount", request.Amount);
        cmd.Parameters.AddWithValue("@PaymentMode", request.PaymentMode);
        cmd.Parameters.AddWithValue("@AccountDetails", (object?)request.AccountDetails ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ScheduleType", request.ScheduleType);
        cmd.Parameters.AddWithValue("@RecurrencePattern", (object?)request.RecurrencePattern ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@StartDate", request.StartDate);
        cmd.Parameters.AddWithValue("@EndDate", (object?)request.EndDate ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@NextPaymentDate", request.NextPaymentDate);
        cmd.Parameters.AddWithValue("@AlertDaysBefore", request.AlertDaysBefore);
        cmd.Parameters.AddWithValue("@IsAlertEnabled", request.IsAlertEnabled);
        cmd.Parameters.AddWithValue("@Notes", (object?)request.Notes ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@CreatedBy", (object?)CurrentUserId ?? DBNull.Value);

        var newId = (int)await cmd.ExecuteScalarAsync();

        await Log(ActivityType.Insert, ActivityModule.OwnerContracts,
            $"Created payment schedule '{request.ScheduleName}' for Owner#{request.OwnerId}",
            newId.ToString(), "OwnerPaymentSchedule");

        return Ok(ApiResponse<object>.Ok(new { Id = newId }, "Payment schedule created successfully."));
    }

    // ══════════════════════════════════════════════════════════════════════════
    // PUT api/OwnerPaymentSchedule/{id}
    // Update payment schedule
    // ══════════════════════════════════════════════════════════════════════════
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateOwnerPaymentScheduleRequest request)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        var updates = new List<string>();
        var cmd = new SqlCommand { Connection = conn };

        if (request.ScheduleName != null)
        {
            updates.Add("ScheduleName = @ScheduleName");
            cmd.Parameters.AddWithValue("@ScheduleName", request.ScheduleName);
        }
        if (request.PaymentType != null)
        {
            updates.Add("PaymentType = @PaymentType");
            cmd.Parameters.AddWithValue("@PaymentType", request.PaymentType);
        }
        if (request.Amount.HasValue)
        {
            updates.Add("Amount = @Amount");
            cmd.Parameters.AddWithValue("@Amount", request.Amount.Value);
        }
        if (request.PaymentMode != null)
        {
            updates.Add("PaymentMode = @PaymentMode");
            cmd.Parameters.AddWithValue("@PaymentMode", request.PaymentMode);
        }
        if (request.AccountDetails != null)
        {
            updates.Add("AccountDetails = @AccountDetails");
            cmd.Parameters.AddWithValue("@AccountDetails", request.AccountDetails);
        }
        if (request.NextPaymentDate.HasValue)
        {
            updates.Add("NextPaymentDate = @NextPaymentDate");
            cmd.Parameters.AddWithValue("@NextPaymentDate", request.NextPaymentDate.Value);
        }
        if (request.LastPaymentDate.HasValue)
        {
            updates.Add("LastPaymentDate = @LastPaymentDate");
            cmd.Parameters.AddWithValue("@LastPaymentDate", request.LastPaymentDate.Value);
        }
        if (request.AlertDaysBefore.HasValue)
        {
            updates.Add("AlertDaysBefore = @AlertDaysBefore");
            cmd.Parameters.AddWithValue("@AlertDaysBefore", request.AlertDaysBefore.Value);
        }
        if (request.IsAlertEnabled.HasValue)
        {
            updates.Add("IsAlertEnabled = @IsAlertEnabled");
            cmd.Parameters.AddWithValue("@IsAlertEnabled", request.IsAlertEnabled.Value);
        }
        if (request.Status != null)
        {
            updates.Add("Status = @Status");
            cmd.Parameters.AddWithValue("@Status", request.Status);
        }
        if (request.Notes != null)
        {
            updates.Add("Notes = @Notes");
            cmd.Parameters.AddWithValue("@Notes", request.Notes);
        }

        if (updates.Count == 0)
            return BadRequest(ApiResponse<object>.Fail("No fields to update."));

        updates.Add("UpdatedBy = @UpdatedBy");
        updates.Add("UpdatedAt = GETDATE()");
        cmd.Parameters.AddWithValue("@UpdatedBy", (object?)CurrentUserId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Id", id);

        cmd.CommandText = $"UPDATE OwnerPaymentSchedule SET {string.Join(", ", updates)} WHERE Id = @Id AND IsDeleted = 0";

        var rowsAffected = await cmd.ExecuteNonQueryAsync();

        if (rowsAffected == 0)
            return NotFound(ApiResponse<object>.Fail($"Payment schedule with ID {id} not found."));

        await Log(ActivityType.Update, ActivityModule.OwnerContracts,
            $"Updated payment schedule ID#{id}",
            id.ToString(), "OwnerPaymentSchedule");

        return Ok(ApiResponse<object>.Ok(null, "Payment schedule updated successfully."));
    }

    // ══════════════════════════════════════════════════════════════════════════
    // DELETE api/OwnerPaymentSchedule/{id}
    // Delete payment schedule (soft delete)
    // ══════════════════════════════════════════════════════════════════════════
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        await using var cmd = new SqlCommand(@"
            UPDATE OwnerPaymentSchedule 
            SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = GETDATE()
            WHERE Id = @Id AND IsDeleted = 0", conn);

        cmd.Parameters.AddWithValue("@Id", id);
        cmd.Parameters.AddWithValue("@UpdatedBy", (object?)CurrentUserId ?? DBNull.Value);

        var rowsAffected = await cmd.ExecuteNonQueryAsync();

        if (rowsAffected == 0)
            return NotFound(ApiResponse<object>.Fail($"Payment schedule with ID {id} not found."));

        await Log(ActivityType.Delete, ActivityModule.OwnerContracts,
            $"Deleted payment schedule ID#{id}",
            id.ToString(), "OwnerPaymentSchedule");

        return Ok(ApiResponse<bool>.Ok(true, "Payment schedule deleted successfully."));
    }

    // Helper methods
    private static string GetString(SqlDataReader r, string col) =>
        r.IsDBNull(r.GetOrdinal(col)) ? "" : r.GetString(r.GetOrdinal(col));

    private static string? GetStringOrNull(SqlDataReader r, string col) =>
        r.IsDBNull(r.GetOrdinal(col)) ? null : r.GetString(r.GetOrdinal(col));

    private static int GetInt(SqlDataReader r, string col) =>
        r.IsDBNull(r.GetOrdinal(col)) ? 0 : r.GetInt32(r.GetOrdinal(col));

    private static int? GetIntOrNull(SqlDataReader r, string col) =>
        r.IsDBNull(r.GetOrdinal(col)) ? null : r.GetInt32(r.GetOrdinal(col));

    private static decimal GetDecimal(SqlDataReader r, string col) =>
        r.IsDBNull(r.GetOrdinal(col)) ? 0m : r.GetDecimal(r.GetOrdinal(col));

    private static decimal? GetDecimalOrNull(SqlDataReader r, string col) =>
        r.IsDBNull(r.GetOrdinal(col)) ? null : r.GetDecimal(r.GetOrdinal(col));

    private static DateTime GetDateTime(SqlDataReader r, string col) =>
        r.IsDBNull(r.GetOrdinal(col)) ? DateTime.MinValue : r.GetDateTime(r.GetOrdinal(col));

    private static DateTime? GetDateTimeOrNull(SqlDataReader r, string col) =>
        r.IsDBNull(r.GetOrdinal(col)) ? null : r.GetDateTime(r.GetOrdinal(col));

    private static bool GetBool(SqlDataReader r, string col) =>
        !r.IsDBNull(r.GetOrdinal(col)) && r.GetBoolean(r.GetOrdinal(col));
}
