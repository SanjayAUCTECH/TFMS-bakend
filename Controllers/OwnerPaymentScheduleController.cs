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
    // List all masters with first alert preview (for UI list view)
    // ══════════════════════════════════════════════════════════════════════════
    [HttpGet]
    public async Task<IActionResult> GetSchedules([FromQuery] OwnerPaymentScheduleListRequest request)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        await using var cmd = new SqlCommand("sp_GetOwnerPaymentScheduleAlertsList", conn)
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

        var masters = new List<OwnerPaymentScheduleMasterResponse>();

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            masters.Add(new OwnerPaymentScheduleMasterResponse
            {
                OwnerPaymentScheduleMasterId = GetInt(reader, "Id"),
                OwnerId = GetInt(reader, "OwnerId"),
                NumberOfAlerts = GetInt(reader, "NumberOfAlerts"),
                TotalAmount = GetDecimal(reader, "Amount"),
                Status = GetString(reader, "Status"),
                OwnerCode = GetString(reader, "OwnerCode"),
                OwnerName = GetString(reader, "OwnerName"),
                Mobile = GetString(reader, "Mobile"),
                Email = GetString(reader, "Email"),
                NextPaymentDate = GetDateTimeOrNull(reader, "NextPaymentDate"),
                PaymentMode = GetStringOrNull(reader, "PaymentMode"),
                AccountDetails = GetStringOrNull(reader, "AccountDetails"),
                Notes = GetStringOrNull(reader, "Notes"),
                IsAlertEnabled = GetBoolOrNull(reader, "IsAlertEnabled"),
                CreatedAt = GetDateTime(reader, "CreatedAt")
            });
        }
        await reader.CloseAsync();

        int totalRecords = totalParam.Value == DBNull.Value ? 0 : (int)totalParam.Value;

        return Ok(ApiResponse<List<OwnerPaymentScheduleMasterResponse>>.Ok(
            masters,
            $"Retrieved {masters.Count} landlord alert(s).",
            PaginationHelper.Build(totalRecords, request.ResolvedPageNumber, request.ResolvedPageSize)));
    }

    // ══════════════════════════════════════════════════════════════════════════
    // GET api/OwnerPaymentSchedule/detailed
    // List with complete owner details and all alerts in array format (OPTIMIZED)
    // ══════════════════════════════════════════════════════════════════════════
    [HttpGet("detailed")]
    public async Task<IActionResult> GetDetailedSchedules([FromQuery] OwnerPaymentScheduleListRequest request)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        // Single optimized query - Get masters with all their alerts in one go
        await using var cmd = new SqlCommand(@"
            -- Get paginated master IDs first
            WITH MasterPage AS (
                SELECT m.OwnerPaymentScheduleMasterId
                FROM OwnerPaymentScheduleMaster m
                WHERE m.IsDeleted = 0
                  AND (@OwnerId IS NULL OR m.OwnerId = @OwnerId)
                  AND (@Status IS NULL OR m.Status = @Status)
                ORDER BY m.CreatedAt DESC
                OFFSET (@PageNumber - 1) * @PageSize ROWS
                FETCH NEXT @PageSize ROWS ONLY
            ),
            -- Get total count
            TotalCount AS (
                SELECT COUNT(*) AS Total
                FROM OwnerPaymentScheduleMaster m
                WHERE m.IsDeleted = 0
                  AND (@OwnerId IS NULL OR m.OwnerId = @OwnerId)
                  AND (@Status IS NULL OR m.Status = @Status)
            )
            -- Get all data in single query
            SELECT 
                m.OwnerPaymentScheduleMasterId,
                m.OwnerId,
                m.NumberOfAlerts,
                m.TotalAmount,
                m.ActiveAlerts,
                m.InactiveAlerts,
                m.Status AS MasterStatus,
                m.CreatedAt,
                o.Code AS OwnerCode,
                o.Name AS OwnerName,
                o.Contact AS Mobile,
                o.Email,
                a.Id AS AlertId,
                a.Amount AS AlertAmount,
                a.NextPaymentDate,
                a.PaymentMode,
                a.AccountDetails,
                a.Notes,
                a.IsAlertEnabled,
                a.AlertDaysBefore,
                a.Status AS AlertStatus,
                (SELECT Total FROM TotalCount) AS TotalRecords
            FROM MasterPage mp
            INNER JOIN OwnerPaymentScheduleMaster m ON m.OwnerPaymentScheduleMasterId = mp.OwnerPaymentScheduleMasterId
            INNER JOIN Owners o ON o.Id = m.OwnerId
            LEFT JOIN OwnerPaymentSchedule a ON a.OwnerPaymentScheduleMasterId = m.OwnerPaymentScheduleMasterId 
                AND a.IsDeleted = 0
            ORDER BY m.CreatedAt DESC, a.NextPaymentDate ASC", conn);

        cmd.Parameters.AddWithValue("@OwnerId", (object?)request.OwnerId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Status", (object?)request.Status ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@PageNumber", request.ResolvedPageNumber);
        cmd.Parameters.AddWithValue("@PageSize", request.ResolvedPageSize);

        var masterDict = new Dictionary<int, OwnerPaymentScheduleListItemResponse>();
        int totalRecords = 0;

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var masterId = GetInt(reader, "OwnerPaymentScheduleMasterId");
            totalRecords = GetInt(reader, "TotalRecords");

            // Create master if not exists
            if (!masterDict.ContainsKey(masterId))
            {
                masterDict[masterId] = new OwnerPaymentScheduleListItemResponse
                {
                    OwnerPaymentScheduleMasterId = masterId,
                    Status = GetString(reader, "MasterStatus"),
                    CreatedAt = GetDateTime(reader, "CreatedAt"),
                    NumberOfAlerts = GetInt(reader, "NumberOfAlerts"),
                    TotalAmount = GetDecimal(reader, "TotalAmount"),
                    ActiveAlerts = GetInt(reader, "ActiveAlerts"),
                    InactiveAlerts = GetInt(reader, "InactiveAlerts"),
                    Owner = new OwnerDetailsDto
                    {
                        OwnerId = GetInt(reader, "OwnerId"),
                        OwnerCode = GetString(reader, "OwnerCode"),
                        OwnerName = GetString(reader, "OwnerName"),
                        Mobile = GetString(reader, "Mobile"),
                        Email = GetString(reader, "Email")
                    },
                    Alerts = new List<AlertDetailDto>()
                };
            }

            // Add alert if exists (LEFT JOIN might return null)
            if (!reader.IsDBNull(reader.GetOrdinal("AlertId")))
            {
                masterDict[masterId].Alerts.Add(new AlertDetailDto
                {
                    Id = GetInt(reader, "AlertId"),
                    Amount = GetDecimal(reader, "AlertAmount"),
                    NextPaymentDate = GetDateTime(reader, "NextPaymentDate"),
                    PaymentMode = GetString(reader, "PaymentMode"),
                    AccountDetails = GetStringOrNull(reader, "AccountDetails"),
                    Notes = GetStringOrNull(reader, "Notes"),
                    IsAlertEnabled = GetBool(reader, "IsAlertEnabled"),
                    AlertDaysBefore = GetInt(reader, "AlertDaysBefore"),
                    Status = GetString(reader, "AlertStatus")
                });
            }
        }

        var results = masterDict.Values.ToList();

        return Ok(ApiResponse<List<OwnerPaymentScheduleListItemResponse>>.Ok(
            results,
            $"Retrieved {results.Count} landlord alert(s) with details.",
            PaginationHelper.Build(totalRecords, request.ResolvedPageNumber, request.ResolvedPageSize)));
    }

    // ══════════════════════════════════════════════════════════════════════════
    // GET api/OwnerPaymentSchedule/master/{masterId}
    // Get master with all detail alerts
    // ══════════════════════════════════════════════════════════════════════════
    [HttpGet("master/{masterId:int}")]
    public async Task<IActionResult> GetMasterWithDetails(int masterId)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        // Get master info
        await using var masterCmd = new SqlCommand(@"
            SELECT m.*, o.Code AS OwnerCode, o.Name AS OwnerName, o.Contact AS Mobile, o.Email
            FROM OwnerPaymentScheduleMaster m
            INNER JOIN Owners o ON o.Id = m.OwnerId
            WHERE m.OwnerPaymentScheduleMasterId = @MasterId AND m.IsDeleted = 0", conn);

        masterCmd.Parameters.AddWithValue("@MasterId", masterId);

        await using var masterReader = await masterCmd.ExecuteReaderAsync();
        if (!await masterReader.ReadAsync())
            return NotFound(ApiResponse<object>.Fail($"Master record with ID {masterId} not found."));

        var master = new OwnerPaymentScheduleMasterWithDetailsResponse
        {
            OwnerPaymentScheduleMasterId = GetInt(masterReader, "OwnerPaymentScheduleMasterId"),
            OwnerId = GetInt(masterReader, "OwnerId"),
            NumberOfAlerts = GetInt(masterReader, "NumberOfAlerts"),
            TotalAmount = GetDecimal(masterReader, "TotalAmount"),
            ActiveAlerts = GetInt(masterReader, "ActiveAlerts"),
            InactiveAlerts = GetInt(masterReader, "InactiveAlerts"),
            Status = GetString(masterReader, "Status"),
            OwnerCode = GetString(masterReader, "OwnerCode"),
            OwnerName = GetString(masterReader, "OwnerName"),
            Mobile = GetString(masterReader, "Mobile"),
            Email = GetString(masterReader, "Email")
        };
        await masterReader.CloseAsync();

        // Get detail alerts
        await using var detailCmd = new SqlCommand("sp_GetOwnerPaymentScheduleDetailsByMaster", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        detailCmd.Parameters.AddWithValue("@MasterId", masterId);

        await using var detailReader = await detailCmd.ExecuteReaderAsync();
        while (await detailReader.ReadAsync())
        {
            master.Alerts.Add(new OwnerPaymentScheduleDetailResponse
            {
                Id = GetInt(detailReader, "Id"),
                OwnerPaymentScheduleMasterId = GetIntOrNull(detailReader, "OwnerPaymentScheduleMasterId"),
                OwnerId = GetInt(detailReader, "OwnerId"),
                ScheduleName = GetString(detailReader, "ScheduleName"),
                PaymentType = GetString(detailReader, "PaymentType"),
                Amount = GetDecimal(detailReader, "Amount"),
                PaymentMode = GetString(detailReader, "PaymentMode"),
                AccountDetails = GetStringOrNull(detailReader, "AccountDetails"),
                NextPaymentDate = GetDateTime(detailReader, "NextPaymentDate"),
                AlertDaysBefore = GetInt(detailReader, "AlertDaysBefore"),
                IsAlertEnabled = GetBool(detailReader, "IsAlertEnabled"),
                Status = GetString(detailReader, "Status"),
                Notes = GetStringOrNull(detailReader, "Notes"),
                CreatedAt = GetDateTime(detailReader, "CreatedAt"),
                UpdatedAt = GetDateTimeOrNull(detailReader, "UpdatedAt"),
                OwnerCode = GetString(detailReader, "OwnerCode"),
                OwnerName = GetString(detailReader, "OwnerName"),
                DaysUntilPayment = GetInt(detailReader, "DaysUntilPayment")
            });
        }

        return Ok(ApiResponse<OwnerPaymentScheduleMasterWithDetailsResponse>.Ok(
            master, 
            $"Retrieved master with {master.Alerts.Count} alert(s)."));
    }

    // ══════════════════════════════════════════════════════════════════════════
    // GET api/OwnerPaymentSchedule/alerts
    // Get upcoming payment alerts (for dashboard/notifications)
    // ══════════════════════════════════════════════════════════════════════════
    [HttpGet("alerts")]
    public async Task<IActionResult> GetAlerts([FromQuery] int daysAhead = 7, [FromQuery] int? ownerId = null)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        await using var cmd = new SqlCommand("sp_GetOwnerPaymentScheduleUpcomingAlerts", conn)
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
    // POST api/OwnerPaymentSchedule/bulk
    // Create master with multiple detail alerts (UI form submission)
    // ══════════════════════════════════════════════════════════════════════════
    [HttpPost("bulk")]
    public async Task<IActionResult> CreateBulk([FromBody] CreateOwnerPaymentScheduleMasterRequest request)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        if (request.Alerts == null || request.Alerts.Count == 0)
            return BadRequest(ApiResponse<object>.Fail("At least one alert is required."));

        if (request.Alerts.Count != request.NumberOfAlerts)
            return BadRequest(ApiResponse<object>.Fail(
                $"Number of alerts mismatch: Expected {request.NumberOfAlerts}, got {request.Alerts.Count}."));

        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        await using var transaction = await conn.BeginTransactionAsync();

        try
        {
            // 1. Create master record
            await using var masterCmd = new SqlCommand(@"
                INSERT INTO OwnerPaymentScheduleMaster 
                    (OwnerId, NumberOfAlerts, Status, CreatedBy)
                VALUES 
                    (@OwnerId, @NumberOfAlerts, 'Active', @CreatedBy);
                SELECT CAST(SCOPE_IDENTITY() AS INT);", conn, (SqlTransaction)transaction);

            masterCmd.Parameters.AddWithValue("@OwnerId", request.OwnerId);
            masterCmd.Parameters.AddWithValue("@NumberOfAlerts", request.NumberOfAlerts);
            masterCmd.Parameters.AddWithValue("@CreatedBy", (object?)CurrentUserId ?? DBNull.Value);

            var masterId = (int)await masterCmd.ExecuteScalarAsync();

            // 2. Create detail alerts
            int alertIndex = 1;
            foreach (var alert in request.Alerts)
            {
                await using var detailCmd = new SqlCommand(@"
                    INSERT INTO OwnerPaymentSchedule 
                        (OwnerPaymentScheduleMasterId, OwnerId, ScheduleName, PaymentType, Amount, 
                         PaymentMode, AccountDetails, ScheduleType, StartDate, NextPaymentDate, 
                         AlertDaysBefore, IsAlertEnabled, Notes, CreatedBy)
                    VALUES 
                        (@MasterId, @OwnerId, @ScheduleName, @PaymentType, @Amount, 
                         @PaymentMode, @AccountDetails, 'OneTime', @Date, @Date, 
                         @AlertDaysBefore, 1, @Notes, @CreatedBy);", conn, (SqlTransaction)transaction);

                detailCmd.Parameters.AddWithValue("@MasterId", masterId);
                detailCmd.Parameters.AddWithValue("@OwnerId", request.OwnerId);
                detailCmd.Parameters.AddWithValue("@ScheduleName", $"Landlord Alert {alertIndex}");
                detailCmd.Parameters.AddWithValue("@PaymentType", "Owner Payment");
                detailCmd.Parameters.AddWithValue("@Amount", alert.Amount);
                detailCmd.Parameters.AddWithValue("@PaymentMode", alert.PaymentMode);
                detailCmd.Parameters.AddWithValue("@AccountDetails", (object?)alert.AccountDetails ?? DBNull.Value);
                detailCmd.Parameters.AddWithValue("@Date", alert.Date);
                detailCmd.Parameters.AddWithValue("@AlertDaysBefore", alert.AlertDaysBefore);
                detailCmd.Parameters.AddWithValue("@Notes", (object?)alert.Remarks ?? DBNull.Value);
                detailCmd.Parameters.AddWithValue("@CreatedBy", (object?)CurrentUserId ?? DBNull.Value);

                await detailCmd.ExecuteNonQueryAsync();
                alertIndex++;
            }

            // 3. Update master statistics
            await using var statsCmd = new SqlCommand("sp_UpdateOwnerPaymentScheduleMasterStats", conn, (SqlTransaction)transaction)
            {
                CommandType = CommandType.StoredProcedure
            };
            statsCmd.Parameters.AddWithValue("@MasterId", masterId);
            await statsCmd.ExecuteNonQueryAsync();

            await transaction.CommitAsync();

            await Log(ActivityType.Insert, ActivityModule.OwnerContracts,
                $"Created landlord alerts (Master ID: {masterId}) with {request.NumberOfAlerts} alert(s) for Owner#{request.OwnerId}",
                masterId.ToString(), "OwnerPaymentScheduleMaster");

            return Ok(ApiResponse<object>.Ok(
                new { MasterId = masterId, AlertsCreated = request.NumberOfAlerts }, 
                $"{request.NumberOfAlerts} landlord alert(s) created successfully."));
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return StatusCode(500, ApiResponse<object>.Fail($"Failed to create alerts: {ex.Message}"));
        }
    }

    // ══════════════════════════════════════════════════════════════════════════
    // PUT api/OwnerPaymentSchedule/{id}
    // Update single detail alert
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

        cmd.CommandText = $@"
            UPDATE OwnerPaymentSchedule 
            SET {string.Join(", ", updates)} 
            OUTPUT INSERTED.OwnerPaymentScheduleMasterId
            WHERE Id = @Id AND IsDeleted = 0";

        var result = await cmd.ExecuteScalarAsync();
        if (result == null || result == DBNull.Value)
            return NotFound(ApiResponse<object>.Fail($"Alert with ID {id} not found."));

        var masterId = (int)result;

        // Update master statistics
        await using var statsCmd = new SqlCommand("sp_UpdateOwnerPaymentScheduleMasterStats", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        statsCmd.Parameters.AddWithValue("@MasterId", masterId);
        await statsCmd.ExecuteNonQueryAsync();

        await Log(ActivityType.Update, ActivityModule.OwnerContracts,
            $"Updated landlord alert ID#{id}",
            id.ToString(), "OwnerPaymentSchedule");

        return Ok(ApiResponse<object>.Ok(null, "Landlord alert updated successfully."));
    }

    // ══════════════════════════════════════════════════════════════════════════
    // DELETE api/OwnerPaymentSchedule/master/{masterId}
    // Delete master (cascade deletes all detail alerts)
    // ══════════════════════════════════════════════════════════════════════════
    [HttpDelete("master/{masterId:int}")]
    public async Task<IActionResult> DeleteMaster(int masterId)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        await using var cmd = new SqlCommand(@"
            UPDATE OwnerPaymentScheduleMaster 
            SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = GETDATE()
            WHERE OwnerPaymentScheduleMasterId = @MasterId AND IsDeleted = 0;
            
            UPDATE OwnerPaymentSchedule 
            SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = GETDATE()
            WHERE OwnerPaymentScheduleMasterId = @MasterId AND IsDeleted = 0;", conn);

        cmd.Parameters.AddWithValue("@MasterId", masterId);
        cmd.Parameters.AddWithValue("@UpdatedBy", (object?)CurrentUserId ?? DBNull.Value);

        var rowsAffected = await cmd.ExecuteNonQueryAsync();

        if (rowsAffected == 0)
            return NotFound(ApiResponse<object>.Fail($"Master record with ID {masterId} not found."));

        await Log(ActivityType.Delete, ActivityModule.OwnerContracts,
            $"Deleted landlord alerts master ID#{masterId} with all details",
            masterId.ToString(), "OwnerPaymentScheduleMaster");

        return Ok(ApiResponse<bool>.Ok(true, "Landlord alerts deleted successfully."));
    }

    // ══════════════════════════════════════════════════════════════════════════
    // DELETE api/OwnerPaymentSchedule/{id}
    // Delete single detail alert
    // ══════════════════════════════════════════════════════════════════════════
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();

        await using var cmd = new SqlCommand(@"
            UPDATE OwnerPaymentSchedule 
            SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = GETDATE()
            OUTPUT INSERTED.OwnerPaymentScheduleMasterId
            WHERE Id = @Id AND IsDeleted = 0", conn);

        cmd.Parameters.AddWithValue("@Id", id);
        cmd.Parameters.AddWithValue("@UpdatedBy", (object?)CurrentUserId ?? DBNull.Value);

        var result = await cmd.ExecuteScalarAsync();
        if (result == null || result == DBNull.Value)
            return NotFound(ApiResponse<object>.Fail($"Alert with ID {id} not found."));

        var masterId = (int)result;

        // Update master statistics
        await using var statsCmd = new SqlCommand("sp_UpdateOwnerPaymentScheduleMasterStats", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        statsCmd.Parameters.AddWithValue("@MasterId", masterId);
        await statsCmd.ExecuteNonQueryAsync();

        await Log(ActivityType.Delete, ActivityModule.OwnerContracts,
            $"Deleted landlord alert ID#{id}",
            id.ToString(), "OwnerPaymentSchedule");

        return Ok(ApiResponse<bool>.Ok(true, "Landlord alert deleted successfully."));
    }

    // ══════════════════════════════════════════════════════════════════════════
    // Helper methods
    // ══════════════════════════════════════════════════════════════════════════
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

    private static bool? GetBoolOrNull(SqlDataReader r, string col) =>
        r.IsDBNull(r.GetOrdinal(col)) ? null : r.GetBoolean(r.GetOrdinal(col));
}
