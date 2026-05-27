using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.RequestDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace InventorySystemBackend.Services.RequestServices
{
    public class CreateRequestService
    {
        private readonly DatabaseContext dbContext;

        public CreateRequestService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> CreateRequestAsync(
            CreateRequestDTO dto,
            ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();

            try
            {
                var userId = int.Parse(claims.employeeId);
                var userRole = claims.role.ToUpper();

                var fromBranch = await dbContext.Branches
                    .FirstOrDefaultAsync(b => b.branch_id == dto.from_branch);

                if (fromBranch == null)
                    return ServiceResult.Fail("Source branch not found");

                foreach (var item in dto.items)
                {
                    var fromBranchInventory = await dbContext.Inventories
                        .FirstOrDefaultAsync(i =>
                            i.branch_id == dto.from_branch &&
                            i.product_id == item.product_id);

                    if (fromBranchInventory == null)
                    {
                        return ServiceResult.Fail(
                            $"Product ID {item.product_id} is not available in the source branch");
                    }

                    if (fromBranchInventory.product_qty < item.requested_qty)
                    {
                        return ServiceResult.Fail(
                            $"Insufficient quantity for Product ID {item.product_id}");
                    }
                }


                var toBranch = await dbContext.Branches
                    .FirstOrDefaultAsync(b => b.branch_id == dto.to_branch);

                if (toBranch == null)
                    return ServiceResult.Fail("Destination branch not found");

                // 1. Create the main Request
                var request = new Requests
                {
                    from_branch_id = dto.from_branch,
                    to_branch_id = dto.to_branch,

                    employee_id = userId,
                    request_status = "PENDING", // Temporary status, updated below
                    request_message = dto.request_message,
                    request_comment = null,
                    from_branch_name = fromBranch.branch_location,
                    to_branch_name = toBranch.branch_location,
                    request_date_submitted = DateTime.UtcNow
                };

                dbContext.Requests.Add(request);
                await dbContext.SaveChangesAsync(); // Saves to get the request_id

                // 2. Loop through the items DTO and map them to Database Entities
                foreach (var item in dto.items)
                {
                    dbContext.RequestItems.Add(new RequestItems
                    {
                        request_id = request.request_id,

                        product_id = item.product_id,

                        requested_qty = item.requested_qty,
                        received_qty = 0,

                        item_status = "PENDING"
                    });
                }

                // 3. Create the necessary Approvals based on the new 3-Stage Timeline
                var approvals = new List<RequestApprovals>
                {
                    // Stage 1: The Manager of the branch asking for/initiating the request
                    new RequestApprovals
                    {
                        request_id = request.request_id,
                        stage = "REQUESTING_MANAGER",
                        status = "PENDING",
                        approval_order = 1
                    },

                    // Stage 2: The Manager of the branch that has to give up their stock
                    new RequestApprovals
                    {
                        request_id = request.request_id,
                        stage = "FULFILLING_MANAGER",
                        status = "PENDING",
                        approval_order = 2
                    },

                    // Stage 3: The Owner final sign-off
                    new RequestApprovals
                    {
                        request_id = request.request_id,
                        stage = "OWNER",
                        status = "PENDING",
                        approval_order = 3
                    }
                };

                // Set initial status to the first stage
                request.request_status = "PENDING REQUESTING_MANAGER";

                var nextPending = approvals
                    .Where(a => a.status == "PENDING")
                    .OrderBy(a => a.approval_order)
                    .FirstOrDefault();

                request.request_status = nextPending == null
                    ? "APPROVED"
                    : $"PENDING {nextPending.stage}";

                dbContext.RequestApprovals.AddRange(approvals);

                // 4. Create Audit Log (Safely using request_id since display_id is computed by PostgreSQL)
                dbContext.AuditLogs.Add(new AuditLogs
                {
                    employee_display_id = claims.employeeDisplayId,
                    branch_display_id = claims.branchDisplayId,
                    log_action = $"Created Request (Database ID: {request.request_id})",
                    log_module = "Request",

                    log_timestamp = DateTime.UtcNow
                });

                // 5. Finalize Transaction
                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return ServiceResult.Ok(new
                {
                    request.request_id,
                    message = "Request successfully created."
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                // This will now send the ACTUAL database error (like 'Null value in column product_id') 
                // to your React frontend instead of the generic "Error saving changes"
                var innerError = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return ServiceResult.Fail($"Database Error: {innerError}");
            }
        }  
    }
}