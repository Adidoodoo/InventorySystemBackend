using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.TransactionDTOs;
using InventorySystemBackend.Services;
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

        public TransactionController(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        [HttpGet("displayTransactions")]
        public async Task<IActionResult> DisplayTransactions(int page = 1, int pageSize = 20)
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
    }
}