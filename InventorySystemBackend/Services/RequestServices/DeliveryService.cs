using InventorySystemBackend.Data;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.DTOs.RequestDTOs; // Ensure this contains ConfirmDeliveryDTO
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.RequestServices
{
    public class DeliveryService
    {
        private readonly DatabaseContext dbContext;

        public DeliveryService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        // --- 1. DISPATCH LOGIC (Sender marks as In Transit) ---
        public async Task<ServiceResult> DispatchRequestAsync(int requestId, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();
            try
            {
                var userRole = claims.role.ToUpper();
                var userBranchId = int.Parse(claims.branchId);

                var request = await dbContext.Requests
                    .Include(r => r.RequestItems)
                    .FirstOrDefaultAsync(r => r.request_id == requestId);

                if (request == null) return ServiceResult.Fail("Request not found.");
                if (request.request_status != "FOR DISPATCH") return ServiceResult.Fail("Request is not ready for dispatch.");

                if (userRole != "OWNER" && (userRole != "MANAGER" || userBranchId != request.from_branch_id))
                {
                    return ServiceResult.Fail("You are not authorized to dispatch this request.");
                }

                foreach (var item in request.RequestItems)
                {
                    // 🔧 FIXED: Using .Set<Inventory>() instead of .Inventory
                    var senderInventory = await dbContext.Set<Inventory>()
                        .FirstOrDefaultAsync(i => i.product_id == item.product_id && i.branch_id == request.from_branch_id);

                    if (senderInventory == null || senderInventory.product_qty < item.requested_qty)
                    {
                        throw new Exception($"Insufficient stock for Product ID {item.product_id} at the source branch.");
                    }

                    senderInventory.product_qty -= item.requested_qty;
                }

                request.request_status = "IN TRANSIT";

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    employee_display_id = claims.employeeDisplayId,
                    branch_display_id = claims.branchDisplayId,
                    log_action = $"Dispatched Request {request.request_display_id}",
                    log_module = "Delivery",
                    log_timestamp = DateTime.UtcNow
                });

                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return ServiceResult.Ok(new { message = "Request marked as In Transit successfully." });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail($"Dispatch Error: {ex.Message}");
            }
        }

        // --- 2. RECEIVE LOGIC (Receiver confirms delivery) ---
        // 🔧 FIXED: Signature matches the 3 arguments being sent from the Controller
        public async Task<ServiceResult> ReceiveRequestAsync(int requestId, ConfirmDeliveryDTO dto, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();
            try
            {
                var userRole = claims.role.ToUpper();
                var userBranchId = int.Parse(claims.branchId);

                var request = await dbContext.Requests
                    .Include(r => r.RequestItems)
                    .FirstOrDefaultAsync(r => r.request_id == requestId);

                if (request == null) return ServiceResult.Fail("Request not found.");
                if (request.request_status != "IN TRANSIT") return ServiceResult.Fail("Request is not in transit.");

                if (userRole != "OWNER" && (userRole != "MANAGER" || userBranchId != request.to_branch_id))
                {
                    return ServiceResult.Fail("You are not authorized to receive this request.");
                }

                bool hasDiscrepancy = false;

                foreach (var receivedItem in dto.receivedItems)
                {
                    var dbItem = request.RequestItems.FirstOrDefault(i => i.request_item_id == receivedItem.request_item_id);
                    if (dbItem == null) continue;

                    dbItem.received_qty = receivedItem.received_qty;
                    dbItem.remarks = receivedItem.remarks;
                    dbItem.item_status = "RECEIVED";

                    if (dbItem.received_qty < dbItem.requested_qty)
                    {
                        hasDiscrepancy = true;
                    }

                    // 🔧 FIXED: Using .Set<Inventory>() instead of .Inventory
                    var receiverInventory = await dbContext.Set<Inventory>()
                        .FirstOrDefaultAsync(i => i.product_id == dbItem.product_id && i.branch_id == request.to_branch_id);

                    if (receiverInventory != null)
                    {
                        receiverInventory.product_qty += dbItem.received_qty;
                    }
                    else
                    {
                        dbContext.Set<Inventory>().Add(new Inventory
                        {
                            product_id = dbItem.product_id,
                            branch_id = request.to_branch_id,
                            product_qty = dbItem.received_qty
                        });
                    }
                }

                request.request_status = hasDiscrepancy ? "PARTIALLY COMPLETED" : "COMPLETED";
                request.request_comment = dto.generalRemarks;

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    employee_display_id = claims.employeeDisplayId,
                    branch_display_id = claims.branchDisplayId,
                    log_action = $"Confirmed Delivery for {request.request_display_id} ({request.request_status})",
                    log_module = "Delivery",
                    log_timestamp = DateTime.UtcNow
                });

                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return ServiceResult.Ok(new { request.request_display_id, request.request_status });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail($"Receive Error: {ex.Message}");
            }
        }
    }
}