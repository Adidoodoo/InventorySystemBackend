using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.RequestDTOs;
using InventorySystemBackend.Models.Entities; // Required for Inventory, Delivery, etc.
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.RequestServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace InventorySystemBackend.Controllers
{
    [Authorize]
    [ApiController]
    // 🔧 ALIGNED with the React frontend fetch calls (api/Deliveries)
    [Route("api/Deliveries")]
    public class DeliveriesController : ControllerBase
    {
        private readonly DeliveryService _deliveryService;
        private readonly DatabaseContext _dbContext; // 🔧 Added to handle the new direct endpoints

        // 🔧 Injected both the Service (for old methods) and DbContext (for new direct methods)
        public DeliveriesController(DeliveryService deliveryService, DatabaseContext dbContext)
        {
            _deliveryService = deliveryService;
            _dbContext = dbContext;
        }

        // ==========================================
        // EXISTING SERVICE-BASED ENDPOINTS
        // ==========================================

        [HttpPatch("{requestId}/dispatch")]
        public async Task<IActionResult> DispatchRequest(int requestId)
        {
            var claims = new ClaimsGetter(User);
            var result = await _deliveryService.DispatchRequestAsync(requestId, claims);

            if (!result.Success) return BadRequest(new { message = result.Message });
            return Ok(result);
        }

        [HttpPatch("{requestId}/receive")]
        public async Task<IActionResult> ReceiveRequest(int requestId, [FromBody] ConfirmDeliveryDTO dto)
        {
            var claims = new ClaimsGetter(User);
            var result = await _deliveryService.ReceiveRequestAsync(requestId, dto, claims);

            if (!result.Success) return BadRequest(new { message = result.Message });
            return Ok(result);
        }

        // ==========================================
        // NEW DIRECT DELIVERY ENDPOINTS
        // ==========================================

        // 1. GET DELIVERY DETAILS (Populates the React UI)
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetDeliveryDetails(int id)
        {
            var delivery = await _dbContext.Deliveries
                .Where(d => d.delivery_id == id)
                .Select(d => new
                {
                    d.delivery_id,
                    d.delivery_display_id,
                    delivery_status = d.delivery_status ?? "INBOUND",
                    d.from_branch_id,
                    d.to_branch_id,
                    items = _dbContext.DeliveryItems
                        .Where(di => di.delivery_id == d.delivery_id)
                        .Join(_dbContext.Products,
                              di => di.product_id,
                              p => p.product_id,
                              (di, p) => new {
                                  product_id = p.product_id,
                                  product_display_id = p.product_display_id,
                                  product_name = p.product_name,
                                  quantity = di.quantity
                              })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (delivery == null) return NotFound("Delivery not found.");

            return Ok(delivery);
        }

        // 2. ACCEPT DELIVERY (Adds items to Branch Inventory directly)
        [HttpPatch("{id:int}/accept")]
        public async Task<IActionResult> AcceptDelivery(int id)
        {
            using var transaction = await _dbContext.Database.BeginTransactionAsync();
            try
            {
                var delivery = await _dbContext.Deliveries.FirstOrDefaultAsync(d => d.delivery_id == id);
                if (delivery == null) return NotFound("Delivery not found.");
                if (delivery.delivery_status == "COMPLETED") return BadRequest("Delivery is already completed.");

                // 1. Update delivery status
                delivery.delivery_status = "COMPLETED";

                // 2. Get all items in this delivery
                var items = await _dbContext.DeliveryItems.Where(di => di.delivery_id == id).ToListAsync();

                // 3. Add to the receiving branch's inventory
                foreach (var item in items)
                {
                    var inventoryRecord = await _dbContext.Inventories
                        .FirstOrDefaultAsync(i => i.product_id == item.product_id && i.branch_id == delivery.to_branch_id);

                    if (inventoryRecord != null)
                    {
                        // Product exists at branch, just add quantity
                        inventoryRecord.product_qty += item.quantity;
                    }
                    else
                    {
                        // Product is new to this branch, create record
                        _dbContext.Inventories.Add(new Inventory
                        {
                            product_id = item.product_id,
                            branch_id = (int)delivery.to_branch_id,
                            product_qty = item.quantity
                        });
                    }
                }

                await _dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new { message = "Delivery accepted and inventory updated." });
            }
            catch (System.Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        // 3. CANCEL DELIVERY
        [HttpPatch("{id:int}/cancel")]
        public async Task<IActionResult> CancelDelivery(int id)
        {
            var delivery = await _dbContext.Deliveries.FirstOrDefaultAsync(d => d.delivery_id == id);
            if (delivery == null) return NotFound("Delivery not found.");

            delivery.delivery_status = "CANCELLED";
            await _dbContext.SaveChangesAsync();

            return Ok(new { message = "Delivery cancelled." });
        }
    }
}