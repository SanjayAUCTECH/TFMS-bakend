# Owner Payment Schedule System - Database Summary

## 📊 DATABASE OBJECTS CREATED

### Date: 09-12-2026
### Database: TFMS_TestSoftwareDB

---

## 1️⃣ TABLE

### **OwnerPaymentSchedule**
- **Created**: 09-12-2026 17:29:44
- **Total Columns**: 23
- **Primary Key**: Id (INT IDENTITY)

#### Columns:

| # | Column Name | Data Type | Nullable | Description |
|---|-------------|-----------|----------|-------------|
| 1 | Id | int | NOT NULL | Primary Key (Identity) |
| 2 | OwnerId | int | NOT NULL | Owner reference (FK to Owners) |
| 3 | OwnerContractId | int | NULL | Optional contract reference |
| 4 | ScheduleName | nvarchar | NOT NULL | Schedule display name |
| 5 | PaymentType | nvarchar | NOT NULL | Type: Monthly Rent, Security Deposit, etc. |
| 6 | Amount | decimal(18,2) | NOT NULL | Payment amount |
| 7 | PaymentMode | nvarchar | NOT NULL | Mode: Cash, Bank Transfer, Cheque |
| 8 | AccountDetails | nvarchar | NULL | Bank/Cheque details |
| 9 | ScheduleType | nvarchar | NOT NULL | OneTime or Recurring |
| 10 | RecurrencePattern | nvarchar | NULL | Monthly, Quarterly, Yearly |
| 11 | StartDate | date | NOT NULL | Schedule start date |
| 12 | EndDate | date | NULL | Schedule end date (for recurring) |
| 13 | NextPaymentDate | date | NOT NULL | Next payment due date |
| 14 | LastPaymentDate | date | NULL | Last payment made date |
| 15 | AlertDaysBefore | int | NOT NULL | Alert X days before payment |
| 16 | IsAlertEnabled | bit | NOT NULL | Enable/disable alerts |
| 17 | Status | nvarchar | NOT NULL | Active, Completed, Cancelled |
| 18 | Notes | nvarchar | NULL | Additional notes |
| 19 | CreatedBy | int | NULL | Created by user ID |
| 20 | CreatedAt | datetime | NOT NULL | Creation timestamp |
| 21 | UpdatedBy | int | NULL | Updated by user ID |
| 22 | UpdatedAt | datetime | NULL | Update timestamp |
| 23 | IsDeleted | bit | NOT NULL | Soft delete flag |

---

## 2️⃣ STORED PROCEDURES

### **sp_GetOwnerPaymentScheduleAlerts**
- **Created**: 09-12-2026 17:42:10
- **Purpose**: Get upcoming payment alerts
- **Parameters**:
  - `@DaysAhead INT = 7` - Look ahead days
  - `@OwnerId INT = NULL` - Optional owner filter

**Returns**: List of alerts with:
- Schedule details
- Owner information
- Contract details (if linked)
- Days until payment
- Priority (High/Medium/Low)

---

### **sp_GetOwnerPaymentSchedules**
- **Created**: 09-12-2026 17:42:10
- **Purpose**: Get paginated list of all schedules
- **Parameters**:
  - `@OwnerId INT = NULL` - Filter by owner
  - `@Status NVARCHAR(20) = NULL` - Filter by status
  - `@PageNumber INT = 1` - Page number
  - `@PageSize INT = 20` - Items per page
  - `@TotalRecords INT OUTPUT` - Total count

**Returns**: Paginated schedule list with owner and contract details

---

## 3️⃣ INDEXES

| Index Name | Type | Columns | Purpose |
|------------|------|---------|---------|
| PK__OwnerPay__* | CLUSTERED | Id | Primary Key |
| IX_OwnerPaymentSchedule_OwnerId | NONCLUSTERED | OwnerId | Fast owner lookups |
| IX_OwnerPaymentSchedule_NextPaymentDate | NONCLUSTERED | NextPaymentDate | Fast date range queries |
| IX_OwnerPaymentSchedule_Status | NONCLUSTERED | Status | Fast status filtering |

---

## 4️⃣ FOREIGN KEYS

| FK Name | References | Description |
|---------|------------|-------------|
| FK_OwnerPaymentSchedule_Owner | Owners(Id) | Links to owner record |
| FK_OwnerPaymentSchedule_OwnerContract | OwnerContracts(Id) | Links to contract (optional) |
| FK_OwnerPaymentSchedule_CreatedBy | AppUsers(Id) | Audit: Created by user |
| FK_OwnerPaymentSchedule_UpdatedBy | AppUsers(Id) | Audit: Updated by user |

---

## 🎯 KEY FEATURES

1. **Payment Scheduling**: Track when to pay owners/landlords
2. **Alert System**: Automatic alerts X days before payment
3. **Priority System**: High/Medium/Low based on urgency
4. **Recurring Payments**: Support for monthly/quarterly/yearly schedules
5. **Contract Linking**: Optional link to owner contracts
6. **Audit Trail**: Track who created/updated records
7. **Soft Delete**: Records are marked deleted, not physically removed
8. **Status Management**: Active/Completed/Cancelled states

---

## 📝 USAGE EXAMPLE

```sql
-- Get alerts for next 7 days
EXEC sp_GetOwnerPaymentScheduleAlerts @DaysAhead = 7

-- Get all schedules for a specific owner
EXEC sp_GetOwnerPaymentSchedules @OwnerId = 1, @PageNumber = 1, @PageSize = 20

-- Get active schedules only
EXEC sp_GetOwnerPaymentSchedules @Status = 'Active', @PageNumber = 1, @PageSize = 50
```

---

## 🔄 MAINTENANCE

### Backup Recommendation
- Daily backup of `OwnerPaymentSchedule` table
- Weekly backup of stored procedures

### Cleanup
```sql
-- Soft delete old completed schedules (optional)
UPDATE OwnerPaymentSchedule 
SET IsDeleted = 1 
WHERE Status = 'Completed' 
  AND DATEDIFF(MONTH, UpdatedAt, GETDATE()) > 12
```

---

## ✅ INTEGRATION

- **Backend API**: `/api/OwnerPaymentSchedule`
- **Frontend UI**: Admin & HR → Owner Payment Schedule
- **Menu Route**: `/owner-payment-schedule`

---

**Created by**: TFMS Development Team  
**Date**: 09-12-2026  
**Version**: 1.0
