using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.POSDTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace InventorySystemBackend.Services
{
    public class POSService
    {
        private readonly DatabaseContext dbContext;
        private readonly InventoryService inventoryService;
        private readonly DiscountApplyingService discountService;
        private readonly PaymentService paymentService;

        public POSService(DatabaseContext dbContext, InventoryService inventoryService, DiscountApplyingService discountService, PaymentService paymentService)
        {
            this.dbContext = dbContext;
            this.inventoryService = inventoryService;
            this.discountService = discountService;
            this.paymentService = paymentService;
        }

        public async Task<ServiceResult> CheckoutAsync(POSDTO posdto, ClaimsGetter claims)
        {
            if (posdto == null || posdto.items == null || !posdto.items.Any())
                return ServiceResult.Fail("No items provided");

            // Normalization to ensure C# catches the JSON
            posdto.amount_paid = posdto.amount_paid > 0 ? posdto.amount_paid : posdto.amountPaid;
            posdto.discount_id = posdto.discount_id > 0 ? posdto.discount_id : posdto.discountId;
            posdto.payment_method = !string.IsNullOrEmpty(posdto.payment_method) ? posdto.payment_method : (posdto.paymentMethod ?? "CASH");
            posdto.reference_id = !string.IsNullOrEmpty(posdto.reference_id) ? posdto.reference_id : posdto.referenceId;

            if (posdto.amount_paid <= 0)
                return ServiceResult.Fail("Invalid payment amount");

            using var transaction = await dbContext.Database.BeginTransactionAsync();

            try
            {
                int employeeId = Convert.ToInt32(claims.employeeId);
                int branchId = Convert.ToInt32(claims.branchId);
                string employeeDisplayId = claims.employeeDisplayId;
                string branchDisplayId = claims.branchDisplayId;
                string employeeName = claims.employeeName;

                var order = new SalesOrder
                {
                    employee_id = employeeId,
                    branch_id = branchId,
                    sales_timestamp = DateTime.UtcNow
                };

                dbContext.SalesOrders.Add(order);
                await dbContext.SaveChangesAsync();

                var (total, orderDetails, error) = await inventoryService.ProcessItems(posdto.items, branchId, order.sales_order_id);

                if (error != null)
                    return ServiceResult.Fail(error);

                if (posdto.discount_id > 0)
                {
                    total = await discountService.ApplyDiscount(posdto.discount_id, total);
                }

                bool isGCash = posdto.payment_method.Equals("GCASH", StringComparison.OrdinalIgnoreCase);

                // 🔧 YOUR BUSINESS RULE IMPLEMENTED:
                if (isGCash)
                {
                    // For GCash, bypass validation. The staff verified it. 
                    // Force the backend total to match the physically verified amount sent by React.
                    total = posdto.amount_paid;
                }
                else if (posdto.amount_paid < (total - 0.01m))
                {
                    // For Cash, keep the strict cashier validation
                    return ServiceResult.Fail($"Amount paid (₱{posdto.amount_paid}) is less than total (₱{total}).");
                }

                order.total_amount = total;

                dbContext.SalesOrderDetails.AddRange(orderDetails);

                var payment = await paymentService.CreatePayment(order.sales_order_id, posdto, total);

                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                var subtotal = orderDetails.Sum(x => x.unit_price * x.quantity);
                var vatableSales = Math.Round(total / 1.12m, 2);
                var vatAmount = Math.Round(total - vatableSales, 2);

                var productIds = orderDetails.Select(o => o.product_id).ToList();
                var productNames = await dbContext.Products
                    .Where(p => productIds.Contains(p.product_id))
                    .ToDictionaryAsync(p => p.product_id, p => p.product_name);

                var receipt = new ReceiptDTO
                {
                    receipt_number = order.sales_order_display_id,
                    transaction_date = order.sales_timestamp,
                    items = orderDetails.Select(od => new ReceiptItemDTO
                    {
                        product_name = productNames.ContainsKey(od.product_id) ? productNames[od.product_id] : "Unknown",
                        quantity = od.quantity,
                        unit_price = od.unit_price,
                        total_price = od.unit_price * od.quantity
                    }).ToList(),

                    subtotal = subtotal,
                    discount_amount = subtotal - total,
                    total = total,
                    payment_method = posdto.payment_method,
                    amount_paid = payment.amount_paid,
                    change = payment.change_amount,
                    vatable_sales = vatableSales,
                    vat_amount = vatAmount,
                    branch = branchDisplayId,
                    transaction_id = payment.payment_display_id,
                    employee_id = employeeDisplayId,
                    employee_name = employeeName
                };

                return ServiceResult.Ok(new
                {
                    order.sales_order_display_id,
                    payment.payment_display_id,
                    receipt
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail($"Database Save Error: {ex.InnerException?.Message ?? ex.Message}");
            }
        }
    }
}