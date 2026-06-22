using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.DTOs.ProductDTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.DisplayAndFilteringServices;
using InventorySystemBackend.Services.EmployeeServices;
using InventorySystemBackend.Services.ProductServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
<<<<<<< HEAD
using System;
using System.Linq;
using System.Threading.Tasks;
=======
using static System.Net.WebRequestMethods;
>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54

namespace InventorySystemBackend.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class ProductsController : ControllerBase
    {
        private readonly DatabaseContext dbContext;
        private readonly ProductAddingService productAddingService;
        private readonly ProductUpdatingService productUpdatingService;
        private readonly ProductListDisplayService productListDisplayService;

        public ProductsController(DatabaseContext dbContext, 
            ProductAddingService productAddingService, 
            ProductUpdatingService productUpdatingService,
            ProductListDisplayService productListDisplayService)
        {
            this.dbContext = dbContext;
            this.productAddingService = productAddingService;
            this.productUpdatingService = productUpdatingService;
            this.productListDisplayService = productListDisplayService;
        }

        [HttpGet("displayAll")]
        public async Task<IActionResult> DisplayProducts([FromQuery] ProductFilterDTO filter)
        {
<<<<<<< HEAD
            // 🔧 FIXED: Handle NULL statuses in the count
            var totalProducts = await dbContext.Products
                .Where(p => p.product_status != "ARCHIVED" || p.product_status == null)
                .CountAsync();

            var totalProductsPages = (int)Math.Ceiling(totalProducts / (double)pageSize);

            // 🔧 FIXED: Handle NULL statuses in the display list
            var displayList = await dbContext.Products
                .Where(p => p.product_status != "ARCHIVED" || p.product_status == null)
                .OrderByDescending(p => p.product_date_created)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new DisplayProductDTO
                {
                    product_id = p.product_id,
                    product_display_id = p.product_display_id,
                    product_name = p.product_name,
                    product_type = p.product_type,
                    product_gender = p.product_gender,
                    product_barcode = p.product_barcode,
                    product_date_created = p.product_date_created,
                    product_description = p.product_description,
                    product_price = p.product_price,
                    product_image_url = p.product_image_url,
                    total_stock = dbContext.Set<Inventory>().Where(i => i.product_id == p.product_id).Sum(i => i.product_qty)
                })
                .ToListAsync();

            return Ok(new
            {
                totalProducts,
                totalProductsPages,
                page,
                pageSize,
                data = displayList
            });
=======
            var claims = new ClaimsGetter(User);
            var branchId = int.Parse(claims.branchId);
            var role = claims.role;

            var result = await productListDisplayService.DisplayProducts(filter);

            return Ok(result.Data);
>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54
        }

        [HttpGet("displayOne/{id:int}")]
        public IActionResult DisplayProductByID(int id)
        {
            var product = dbContext.Products.FirstOrDefault(p => p.product_id == id);

            if (product == null)
                return NotFound(new { message = "Product not found" });

            return Ok(product);
        }

        [HttpPost("add")]
        public async Task<IActionResult> AddProducts(AddProductDTO dto)
        {
            var claims = new ClaimsGetter(User);
            var result = await productAddingService.AddProductAsync(dto, claims);

            if (!result.Success)
                return BadRequest(new { message = result.Message });

            return Ok(result.Data);
        }

        [HttpPut("updateProduct/{id:int}")]
        public async Task<IActionResult> UpdateProductInformation(int id, UpdateProductDTO dto)
        {
            var claims = new ClaimsGetter(User);
            var result = await productUpdatingService.UpdateProductAsync(id, dto, claims);

            if (!result.Success)
                return BadRequest(new { message = result.Message });

            return Ok(result.Data);
        }

        [HttpGet("displayOneProduct/{id:int}")]
        public async Task<IActionResult> ProductDetails(int id)
        {
            // 🔧 FIXED: Handle NULL statuses in details view (wrapped in parentheses!)
            var displayProduct = await dbContext.Products
                .Where(i => i.product_id == id && (i.product_status != "ARCHIVED" || i.product_status == null))
                .Select(i => new DisplayProductDTO
                {
                    product_id = i.product_id,
                    product_display_id = i.product_display_id,
                    product_name = i.product_name,
                    product_type = i.product_type,
                    product_gender = i.product_gender,
                    product_barcode = i.product_barcode,
                    product_date_created = i.product_date_created,
                    product_description = i.product_description,
                    product_price = i.product_price,
                    product_image_url = i.product_image_url,
                    total_stock = dbContext.Set<Inventory>().Where(inv => inv.product_id == i.product_id).Sum(inv => inv.product_qty)
                })
                .FirstOrDefaultAsync();

            if (displayProduct == null)
            {
                return NotFound(new { message = "Product not found or archived" });
            }

            return Ok(displayProduct);
        }

        [HttpPatch("archive/{id:int}")]
        public async Task<IActionResult> ArchiveProduct(int id)
        {
            var claims = new ClaimsGetter(User);
            if (claims.role.ToUpper() != "OWNER")
            {
                return Unauthorized(new { message = "Only owners can archive products." });
            }

            var product = await dbContext.Products.FirstOrDefaultAsync(p => p.product_id == id);

            if (product == null)
            {
                return NotFound(new { message = "Product not found." });
            }

            var totalStock = await dbContext.Set<Inventory>()
                .Where(i => i.product_id == id)
                .SumAsync(i => i.product_qty);

            if (totalStock > 0)
            {
                return BadRequest(new { message = $"Cannot archive product. There are still {totalStock} units in inventory across all branches." });
            }

            // Execute the Soft Delete
            product.product_status = "ARCHIVED";

            dbContext.AuditLogs.Add(new AuditLogs
            {
                employee_display_id = claims.employeeDisplayId,
                branch_display_id = claims.branchDisplayId,
                log_action = $"Archived Product: {product.product_name} ({product.product_display_id})",
                log_module = "Products",
                log_timestamp = DateTime.UtcNow
            });

            await dbContext.SaveChangesAsync();

            return Ok(new { message = "Product archived successfully." });
        }

        // =================================================================
        // 🔧 NEW ENDPOINT: Fetch specifically for the POS (PointOfSalePage.jsx)
        // =================================================================
        [HttpGet("branch/{branchId:int}/pos")]
        public async Task<IActionResult> GetPOSProducts(int branchId)
        {
            try
            {
                var products = await dbContext.Products
                    // Only fetch active (non-archived) products for the POS
                    .Where(p => p.product_status != "ARCHIVED" || p.product_status == null)
                    .Select(p => new
                    {
                        product_id = p.product_id,
                        name = p.product_name,
                        type = p.product_type,
                        gender = p.product_gender,
                        price = p.product_price,
                        imageUrl = p.product_image_url,

                        // Dynamically calculate the total stock for the cashier's specific branch
                        stock = dbContext.Set<Inventory>()
                            .Where(i => i.product_id == p.product_id && i.branch_id == branchId)
                            .Sum(i => (int?)i.product_qty) ?? 0
                    })
                    // Only send products to the POS if they actually have stock! 
                    // (Comment out the next line if you want the cashier to see out-of-stock items)
                    // .Where(p => p.stock > 0) 
                    .ToListAsync();

                return Ok(products);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = $"Internal server error: {ex.Message}" });
            }
        }
    }
}