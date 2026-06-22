using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.RequestDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;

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

                var branches = await dbContext.Branches
                    .Where(b => b.branch_id == dto.from_branch || b.branch_id == dto.to_branch)
                    .ToListAsync();

                var fromBranch = branches.FirstOrDefault(b => b.branch_id == dto.from_branch);
                if (fromBranch == null)
                    return ServiceResult.Fail("Source branch not found");

                var toBranch = branches.FirstOrDefault(b => b.branch_id == dto.to_branch);
                if (toBranch == null)
                    return ServiceResult.Fail("Destination branch not found");

<<<<<<< HEAD
                // 1. Create the main Request
=======
                var productIds = dto.items.Select(i => i.product_id).ToList();

                var inventoryTotals = await dbContext.InventoryBatchItems
                    .Where(b =>
                        productIds.Contains(b.product_id) &&
                        b.InventoryBatch.branch_id == dto.from_branch)
                    .GroupBy(b => b.product_id)
                    .Select(g => new
                    {
                        ProductId = g.Key,
                        TotalQty = g.Sum(x => x.quantity)
                    })
                    .ToDictionaryAsync(x => x.ProductId, x => x.TotalQty);

                foreach (var item in dto.items)
                {
                    inventoryTotals.TryGetValue(item.product_id, out var availableQty);

                    if (availableQty < item.requested_qty)
                    {
                        return ServiceResult.Fail(
                            $"Insufficient quantity for Product ID {item.product_id}"
                        );
                    }
                }

>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54
                var request = new Requests
                {
                    from_branch_id = dto.from_branch,
                    to_branch_id = dto.to_branch,
                    employee_id = userId,
<<<<<<< HEAD
                    request_status = "PENDING", // Temporary status, updated below
=======
                    request_status = "PENDING",
>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54
                    request_message = dto.request_message,
                    request_comment = null,
                    from_branch_name = fromBranch.branch_location,
                    to_branch_name = toBranch.branch_location,
                    request_date_submitted = DateTime.UtcNow
                };

                dbContext.Requests.Add(request);
                await dbContext.SaveChangesAsync(); // Saves to get the request_id

<<<<<<< HEAD
                // 2. Loop through the items DTO and map them to Database Entities
                foreach (var item in dto.items)
=======
                var requestItems = dto.items.Select(item => new RequestItems
>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54
                {
                    request_id = request.request_id,
                    product_id = item.product_id,
                    requested_qty = item.requested_qty,
                    received_qty = 0,
                    item_status = "PENDING"
                }).ToList();

                dbContext.RequestItems.AddRange(requestItems);

                // 3. Create the necessary Approvals based on the new 3-Stage Timeline
                var approvals = new List<RequestApprovals>
                {
                    // Stage 1: The Manager of the branch asking for/initiating the request
                    new RequestApprovals
                    {
                        request_id = request.request_id,
                        stage = "REQUESTING_MANAGER",
<<<<<<< HEAD
                        status = "PENDING",
                        approval_order = 1
                    },

                    // Stage 2: The Manager of the branch that has to give up their stock
=======
                        approval_order = 1,
                        status = "PENDING"
                    },
>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54
                    new RequestApprovals
                    {
                        request_id = request.request_id,
                        stage = "FULFILLING_MANAGER",
<<<<<<< HEAD
                        status = "PENDING",
                        approval_order = 2
                    },

                    // Stage 3: The Owner final sign-off
=======
                        approval_order = 2,
                        status = "PENDING"
                    },
>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54
                    new RequestApprovals
                    {
                        request_id = request.request_id,
                        stage = "OWNER",
<<<<<<< HEAD
                        status = "PENDING",
                        approval_order = 3
                    }
                };

                // Set initial status to the first stage
                request.request_status = "PENDING REQUESTING_MANAGER";
=======
                        approval_order = 3,
                        status = "PENDING"
                    }
                };

                if (userRole == "OWNER")
                {
                    var owner = approvals.First(a => a.stage == "OWNER");

                    owner.status = "APPROVED";
                    owner.approver_id = userId;
                    owner.approved_at = DateTime.UtcNow;
                    owner.remarks = "Auto-approved by owner";
                }
                else if (userRole == "MANAGER")
                {
                    var manager = approvals.First(a => a.stage == "REQUESTING_MANAGER");

                    manager.status = "APPROVED";
                    manager.approver_id = userId;
                    manager.approved_at = DateTime.UtcNow;
                    manager.remarks = "Auto-approved because requester is manager";
                }
>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54

                dbContext.RequestApprovals.AddRange(approvals);

                var nextPending = approvals
                    .Where(a => a.status == "PENDING")
                    .OrderBy(a => a.approval_order)
                    .FirstOrDefault();

                request.request_status = nextPending == null
                    ? "APPROVED"
                    : $"PENDING {nextPending.stage}";

<<<<<<< HEAD
                dbContext.RequestApprovals.AddRange(approvals);

                // 4. Create Audit Log (Safely using request_id since display_id is computed by PostgreSQL)
=======
>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54
                dbContext.AuditLogs.Add(new AuditLogs
                {
                    employee_display_id = claims.employeeDisplayId,
                    branch_display_id = claims.branchDisplayId,
<<<<<<< HEAD
                    log_action = $"Created Request (Database ID: {request.request_id})",
=======
                    log_action = $"Created Request ({request.request_display_id})",
>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54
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
<<<<<<< HEAD
                // This will now send the ACTUAL database error (like 'Null value in column product_id') 
                // to your React frontend instead of the generic "Error saving changes"
                var innerError = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
=======
                var innerError = ex.InnerException?.Message ?? ex.Message;
>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54
                return ServiceResult.Fail($"Database Error: {innerError}");
            }
        }
    }
}