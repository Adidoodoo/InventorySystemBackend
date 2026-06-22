using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs;
using InventorySystemBackend.DTOs.DeliveryDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.DTOs.InventoryDTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services;
<<<<<<< HEAD
using InventorySystemBackend.Services.EmployeeServices;
=======
using InventorySystemBackend.Services.DisplayAndFilteringServices;
>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54
using InventorySystemBackend.Services.ProductServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections;
using System.Data;
using System.Text.RegularExpressions;

namespace InventorySystemBackend.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Policy = "InventoryStaffOrAbove")]
    public class InventoryController : ControllerBase
    {
        private readonly DatabaseContext dbContext;
        private readonly ProductAddingService productAddingService;
        private readonly InventoryListDisplayService productListDisplayService;

        public InventoryController(DatabaseContext dbContext, ProductAddingService productAddingService, InventoryListDisplayService productListDisplayService)
        {
            this.dbContext = dbContext;
            this.productAddingService = productAddingService;
            this.productListDisplayService = productListDisplayService;
        }

        [HttpGet("displayAll")]
<<<<<<< HEAD
        // 🔧 FIXED: Added the forTransfer boolean parameter
        public async Task<IActionResult> DisplayInventory([FromQuery] InventoryFilterDTO filter, bool forTransfer = false)
        {
            var claims = new ClaimsGetter(User);
            var branchId = int.Parse(claims.branchId);
            var role = claims.role.ToUpper();

            // 1. Get base inventory records (Product + Branch combo)
            var query = dbContext.Inventories
                .Include(i => i.Branch)
                .Include(i => i.Products)
                .Where(i => i.Products.product_status != "ARCHIVED" || i.Products.product_status == null)
                .AsQueryable();

            // 🛡️ THE FIX: Only lock the branch if they are NOT an owner AND they are NOT doing a transfer
            if (role != "OWNER" && !forTransfer)
            {
                query = query.Where(i => i.branch_id == branchId);
            }

            if (role == "owner" && !string.IsNullOrEmpty(filter.BranchDisplayId))
            {
                query = query.Where(i =>
                    i.Branch.branch_display_id == filter.BranchDisplayId);
            }

            if (!string.IsNullOrEmpty(filter.ProductName))
            {
                query = query.Where(i =>
                    i.Products.product_name.ToLower()
                    .Contains(filter.SearchQuery.ToLower())
                    ||
                    i.Products.product_display_id.ToLower()
                    .Contains(filter.SearchQuery.ToLower()));
            }

            if (!string.IsNullOrEmpty(filter.ProductType))
            {
                query = query.Where(i =>
                    i.Products.product_type.ToLower() ==
                    filter.ProductType.ToLower());
            }

            if (!string.IsNullOrEmpty(filter.ProductGender))
            {
                query = query.Where(i =>
                    i.Products.product_gender.ToLower() ==
                    filter.ProductGender.ToLower());
            }

            if (!string.IsNullOrEmpty(filter.ProductStatus))
            {
                query = query.Where(i =>
                    i.Products.product_status.ToLower() ==
                    filter.ProductStatus.ToLower());
            }


            var totalInventories = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalInventories / (double)filter.PageCount);

            var allInventories = await query
                .Skip((filter.Page - 1) * filter.PageCount)
                .Take(filter.PageCount)
                .ToListAsync();

            // 2. Fetch related Batches for these specific items
            var productIds = allInventories.Select(i => i.product_id).Distinct().ToList();
            var branchIds = allInventories.Select(i => i.branch_id).Distinct().ToList();

            var relevantBatches = await dbContext.InventoryBatchItems
                .Include(bi => bi.InventoryBatch)
                .ThenInclude(b => b.Branch)
                .Where(bi => productIds.Contains(bi.product_id) && branchIds.Contains(bi.InventoryBatch.branch_id))
                .Where(bi => bi.quantity > 0) // Only fetch batches that still have stock
                .ToListAsync();

            // 3. Map everything into the nested DTO
            var displayList = allInventories.Select(inv => {

                // Extract batches specifically for this product at this branch
                var batchesForThisRow = relevantBatches
                    .Where(bi => bi.product_id == inv.product_id && bi.InventoryBatch.branch_id == inv.branch_id)
                    .Select(bi => new BatchItemDTO
                    {
                        batch_item_id = bi.batch_item_id,
                        batch_id = bi.batch_id,
                        batch_display_id = bi.InventoryBatch.batch_display_id,
                        branch_name = bi.InventoryBatch.Branch.branch_location,
                        quantity = bi.quantity,
                        date_received = bi.InventoryBatch.created_at,
                        target_date = bi.expiry_date
                    })
                    .OrderBy(b => b.target_date) // Sort by closest expiration
                    .ToList();

                return new DisplayInventoryDTO
                {
                    product_id = inv.product_id,
                    branch_display_id = inv.Branch.branch_display_id,
                    branch_name = inv.Branch.branch_location,

                    // 🔧 Dynamically sum the quantities directly from active batches!
                    product_qty = batchesForThisRow.Sum(b => b.quantity),
                    total_units = batchesForThisRow.Sum(b => b.quantity),
                    total_batches = batchesForThisRow.Count,
                    Batches = batchesForThisRow,

                    product_display_id = inv.Products.product_display_id,
                    product_name = inv.Products.product_name,
                    product_type = inv.Products.product_type,
                    product_gender = inv.Products.product_gender,
                    product_barcode = inv.Products.product_barcode,
                    product_status = inv.Products.product_status,
                    product_price = inv.Products.product_price,
                    product_image_url = inv.Products.product_image_url,
                    product_date_created = inv.Products.product_date_created
                };
            }).ToList();

            return Ok(new
            {
                totalInventories,
                totalInventoriesPages = totalPages,
                page = filter.Page,
                pageCount = filter.PageCount,
                data = displayList
            });
=======
        public async Task<IActionResult> DisplayInventory([FromQuery] ProductFilterDTO filter)
        {
            var claims = new ClaimsGetter(User);
            var result = await productListDisplayService.DisplayInventory(filter, claims);
            return Ok(result.Data);
>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54
        }

        [HttpPost("add")]
        public async Task<IActionResult> AddInventory(AddInventoryDTO dto)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();
            try
            {
                var claims = new ClaimsGetter(User);
<<<<<<< HEAD
                var user = claims.employeeDisplayId;
                var userBranch = claims.branchDisplayId;
                var branch_id = int.Parse(claims.branchId);

                var existingInventory = await dbContext.Inventories
                    .FirstOrDefaultAsync(i => i.product_id == dto.product_id && i.branch_id == branch_id);
=======
                var branch_id = int.Parse(claims.branchId);
                var user = claims.employeeDisplayId;
                var userBranch = claims.branchDisplayId;

                var existingInventory = await dbContext.Inventories
                    .FirstOrDefaultAsync(i =>
                        i.product_id == dto.product_id &&
                        i.branch_id == branch_id);
>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54

                var product = await dbContext.Products
                    .FirstOrDefaultAsync(p => p.product_id == dto.product_id);

                if (product == null) return BadRequest("Product not found.");
                if (product.product_status == "ARCHIVED") return BadRequest("Product is archived.");
                if (existingInventory != null) return BadRequest("Product already exists in branch inventory.");

<<<<<<< HEAD
=======
                if (product.product_status != "active")
                    return BadRequest("Product is arhived.");

                if (existingInventory != null)
                    return BadRequest("Product already exists in branch inventory.");

>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54
                dbContext.Inventories.Add(new Inventory
                {
                    product_id = dto.product_id,
                    branch_id = branch_id,
<<<<<<< HEAD
                    product_qty = 0
                });
=======
                });

                await dbContext.SaveChangesAsync();
>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    employee_display_id = user,
                    branch_display_id = userBranch,
                    log_action = $"Added to inventory ({product.product_display_id})",
                    log_module = "Inventory Management",
                    log_timestamp = DateTime.UtcNow
<<<<<<< HEAD
                };

                dbContext.AuditLogs.Add(audit);
=======
                });

>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54
                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok("Inventory updated.");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, ex.ToString());
            }
        }

        [HttpPatch("updateQuantity/{productId:int}")]
        public async Task<IActionResult> UpdateQuantity(int productId, int inserted_qty)
        {
            if (inserted_qty >= 0)
                return BadRequest("This is for deduction of stock only");

<<<<<<< HEAD
            var existingInventory = await dbContext.Inventories
                .FirstOrDefaultAsync(i => i.product_id == id && i.branch_id == branch_id);

            if (existingInventory == null) return NotFound();

            var updatedQty = existingInventory.product_qty + qty;
            if (updatedQty < 0) return BadRequest("Product cannot be negative.");

            existingInventory.product_qty = updatedQty;
            await dbContext.SaveChangesAsync();

            return Ok(new { existingInventory.product_id, existingInventory.product_qty });
=======
            var deduct = Math.Abs(inserted_qty);

            var batches = await dbContext.InventoryBatchItems
                .Include(b => b.InventoryBatch)
                .Where(b => b.product_id == productId)
                .OrderBy(b => b.created_at)
                .ToListAsync();

            foreach (var batch in batches)
            {
                if (deduct <= 0)
                    break;

                if (batch.quantity <= 0)
                    continue;

                if (batch.quantity >= deduct)
                {
                    batch.quantity -= deduct;
                    deduct = 0;
                }
                else
                {
                    deduct -= batch.quantity;
                    batch.quantity = 0;
                }
            }

            if (deduct > 0)
                return BadRequest("Insufficient batch stock");

            await dbContext.SaveChangesAsync();

            return Ok(new
            {
                message = $"Deducted {Math.Abs(inserted_qty)} from {productId}"
            });
>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54
        }

        [HttpGet("displayOneInventory/{id:int}")]
        public async Task<IActionResult> InventoryDetails(int id)
        {
            var claims = new ClaimsGetter(User);
            var branchId = int.Parse(claims.branchId);
<<<<<<< HEAD
            var role = claims.role.ToUpper();

            var query = dbContext.Inventories
                .Include(i => i.Branch)
                .Include(i => i.Products)
                .Where(i => i.product_id == id);

            if (role != "OWNER")
            {
                query = query.Where(i => i.branch_id == branchId);
            }
=======
            var role = claims.role;

            var query = dbContext.Inventories
                .Include(i => i.Branch)
                .Include(i => i.Products)
                .Where(i => i.product_id == id);

            if (role != "OWNER")
            {
                query = query.Where(i => i.branch_id == branchId);
            }

            var displayInventory = await query.Select(i => new DisplayInventoryDTO
            {
                product_id = i.product_id,
                branch_display_id = i.Branch.branch_display_id,
                branch_name = i.Branch.branch_location,
                product_qty = dbContext.InventoryBatchItems
                    .Where(b => b.product_id == i.product_id && b.InventoryBatch.branch_id == i.branch_id)
                    .Sum(b => (int?)b.quantity) ?? 0,
                product_display_id = i.Products.product_display_id,
                product_name = i.Products.product_name,
                product_type = i.Products.product_type,
                product_gender = i.Products.product_gender,
                product_barcode = i.Products.product_barcode,
                product_status = i.Products.product_status,
                product_price = i.Products.product_price,
                product_image_url = i.Products.product_image_url,
                product_date_created = i.Products.product_date_created
            }).FirstOrDefaultAsync();

            if (displayInventory == null)
                return NotFound(new { message = "Inventory not found" });
>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54

            var inventoryRecord = await query.FirstOrDefaultAsync();

            if (inventoryRecord == null) return NotFound(new { message = "Inventory not found" });

            // Fetch batches just for this item
            var batches = await dbContext.InventoryBatchItems
                .Include(bi => bi.InventoryBatch)
                .ThenInclude(b => b.Branch)
                .Where(bi => bi.product_id == id && bi.InventoryBatch.branch_id == inventoryRecord.branch_id && bi.quantity > 0)
                .Select(bi => new BatchItemDTO
                {
                    batch_item_id = bi.batch_item_id,
                    batch_id = bi.batch_id,
                    batch_display_id = bi.InventoryBatch.batch_display_id,
                    branch_name = bi.InventoryBatch.Branch.branch_location,
                    quantity = bi.quantity,
                    date_received = bi.InventoryBatch.created_at,
                    target_date = bi.expiry_date
                })
                .OrderBy(b => b.target_date)
                .ToListAsync();

            var displayInventory = new DisplayInventoryDTO
            {
                product_id = inventoryRecord.product_id,
                branch_display_id = inventoryRecord.Branch.branch_display_id,
                branch_name = inventoryRecord.Branch.branch_location,
                product_qty = batches.Sum(b => b.quantity),
                total_units = batches.Sum(b => b.quantity),
                total_batches = batches.Count,
                Batches = batches,

                product_display_id = inventoryRecord.Products.product_display_id,
                product_name = inventoryRecord.Products.product_name,
                product_type = inventoryRecord.Products.product_type,
                product_gender = inventoryRecord.Products.product_gender,
                product_barcode = inventoryRecord.Products.product_barcode,
                product_status = inventoryRecord.Products.product_status,
                product_price = inventoryRecord.Products.product_price,
                product_image_url = inventoryRecord.Products.product_image_url,
                product_date_created = inventoryRecord.Products.product_date_created
            };

            return Ok(displayInventory);
        }

        [HttpGet("productBatches/{productId:int}")]
        public async Task<IActionResult> GetProductBatches(int productId)
        {
            var claims = new ClaimsGetter(User);
            var branchId = int.Parse(claims.branchId);
            var role = claims.role.ToUpper();

            var batchQuery = dbContext.InventoryBatchItems
                .Include(b => b.InventoryBatch)
                .Include(b => b.Product)
                .Where(b => b.product_id == productId);

            if (role != "OWNER")
            {
                batchQuery = batchQuery.Where(b => b.InventoryBatch.branch_id == branchId);
            }

            var batches = await batchQuery
                .OrderByDescending(b => b.created_at)
                .Select(b => new
                {
                    b.batch_id,
                    b.batch_item_id,
                    b.product_id,
                    b.Product.product_name,
                    b.InventoryBatch.branch_id,
                    branch_location = b.InventoryBatch.Branch.branch_location,
                    b.quantity,
                    b.created_at
                })
                .ToListAsync();

            var batch_total = batches.Sum(b => b.quantity);

<<<<<<< HEAD
            return Ok(new
            {
                product_id = productId,
                batch_total = totalFromBatches,
=======
            var inventory_total = await dbContext.InventoryBatchItems
                .Where(b => b.product_id == productId &&
                            (role == "OWNER" || b.InventoryBatch.branch_id == branchId))
                .SumAsync(b => (int?)b.quantity) ?? 0;

            return Ok(new
            {
                product_id = productId,
                inventory_total,
                batch_total,
>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54
                batches
            });
        }
    }
}