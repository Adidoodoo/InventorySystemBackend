using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.TransactionDTOs;
<<<<<<< HEAD
=======
using InventorySystemBackend.DTOs.FilterDTOs;
>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.ArchivingServices;
using InventorySystemBackend.Services.DisplayAndFilteringServices;
using InventorySystemBackend.Services.TransactionServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace InventorySystemBackend.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/Transaction")]
    public class TransactionController : ControllerBase
    {
        private readonly DatabaseContext dbContext;
<<<<<<< HEAD

        public TransactionController(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        [HttpGet("displayTransactions")]
        public async Task<IActionResult> DisplayTransactions(int page = 1, int pageSize = 20)
=======
        private readonly TransactionListDisplayService transactionDisplayService;

        public TransactionController(DatabaseContext dbContext, TransactionListDisplayService transactionDisplayService)
        {
            this.dbContext = dbContext;
            this.transactionDisplayService = transactionDisplayService;
        }

        [HttpGet("displayTransactions")]
        public async Task<IActionResult> DisplayTransactions([FromQuery] TransactionFilterDTO filter)
        {
            var claims = new ClaimsGetter(User);

            var result = await transactionDisplayService.DisplayTransactions(filter, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [HttpGet("generatePDF")]
        public async Task<IActionResult> GenerateTransactionPDF([FromQuery] TransactionFilterDTO filter)
>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54
        {
            var claims = new ClaimsGetter(User);
            var userRole = claims.role;
            var userBranchId = int.Parse(claims.branchId);
<<<<<<< HEAD
            var query = dbContext.SalesOrders.AsQueryable();
=======
            var query = dbContext.SalesOrders
                .Include(i => i.Employee)
                .Include(i => i.Items)
                    .ThenInclude(i => i.Products)
                .AsQueryable();
>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54

            if (userRole != "ADMIN" && userRole != "OWNER")
            {
                query = query.Where(so => so.branch_id == userBranchId);
            }

<<<<<<< HEAD
            var transactionList = await query
                .OrderByDescending(so => so.sales_timestamp)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(so => new
                {
                    so.sales_order_display_id,
                    so.sales_timestamp,
                    // 🔧 Safely pull data, strictly favoring sales_order table
                    amount = so.total_amount,
                    employee = so.Employee != null ? so.Employee.employee_full_name : "Unknown Staff",

                    // Optional: Grabbing items just so the React details column isn't blank
                    items = so.Items.Select(i => new
                    {
                        name = i.Products.product_name,
                        qty = i.quantity
                    }).ToList()
                })
                .ToListAsync();

            var transactionRow = transactionList.Select(x => new DisplayTransactionDTO
            {
                // 🔧 Null-coalescing (??) guarantees no null reference exceptions (Fixes CS8601)
                sales_order_id = x.sales_order_display_id ?? "UNKNOWN",
                processed_by = x.employee ?? "Unknown",
                transaction_date = x.sales_timestamp,
                amount = x.amount,
                product_list = x.items.Select(i => new TransactionItemDTO
                {
                    product_name = i.name ?? "Unknown Item",
                    qty = i.qty
                }).ToList()
            }).ToList();

            return Ok(transactionRow);
        }

        [HttpGet("generatePDF")]
        public async Task<IActionResult> GenerateTransactionPDF(int page = 1, int pageSize = 20)
        {
            var claims = new ClaimsGetter(User);
            var userRole = claims.role;
            var userBranchId = int.Parse(claims.branchId);
            var query = dbContext.SalesOrders.AsQueryable();

            if (userRole != "ADMIN" && userRole != "OWNER")
            {
                query = query.Where(so => so.branch_id == userBranchId);
            }

            var transactionList = await query
                .OrderByDescending(so => so.sales_timestamp)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(so => new
                {
                    so.sales_order_display_id,
                    so.sales_timestamp,
                    amount = so.total_amount,
                    employee = so.Employee != null ? so.Employee.employee_full_name : "Unknown Staff",
                    items = so.Items.Select(i => new
                    {
                        name = i.Products.product_name,
                        qty = i.quantity
                    }).ToList()
                })
                .ToListAsync();

            var transactionRow = transactionList.Select(x => new DisplayTransactionDTO
            {
                sales_order_id = x.sales_order_display_id ?? "UNKNOWN",
                processed_by = x.employee ?? "Unknown",
                transaction_date = x.sales_timestamp,
                amount = x.amount,
                product_list = x.items.Select(i => new TransactionItemDTO
                {
                    product_name = i.name ?? "Unknown Item",
                    qty = i.qty
                }).ToList()
            }).ToList();

            var currentDate = DateTime.Now.ToString("yyyy-MM-dd");
            var document = new TransactionsDocument(transactionRow);
            var pdfBytes = document.GeneratePdf();

            return File(pdfBytes, "application/pdf", $"transaction list {currentDate}.pdf");
        }
=======
            var transactions = await query
                .OrderByDescending(i => i.sales_timestamp)
                .Skip((filter.page - 1) * filter.pageSize)
                .Take(filter.pageSize)
                .ToListAsync();

            var data = transactions.Select(i => new DisplayTransactionDTO
            {
                sales_order_id = i.sales_order_display_id ?? "Unknown",
                processed_by = i.Employee?.employee_full_name ?? "Unknown",
                transaction_date = i.sales_timestamp,
                amount = i.total_amount,
                discount_name = i.Payments.FirstOrDefault()?.discount_name ?? "N/A",
                product_list = i.Items.Select(item => new TransactionItemDTO
                {
                    product_name = item.Products?.product_name ?? "Unknown",
                    qty = item.quantity
                }).ToList()
            }).ToList();

            var currentDate = DateTime.Now.ToString("yyyy-MM-dd");
            var document = new TransactionsDocument(data);
            var pdfBytes = document.GeneratePdf();

            return File(pdfBytes, "application/pdf", $"transaction list {currentDate}.pdf");
        }
>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54
    }
}