using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.POSDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace InventorySystemBackend.Services
{
    public class InventoryService
    {
        private readonly DatabaseContext dbContext;

        public InventoryService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<(decimal, List<SalesOrderDetail>, string?)> ProcessItems(List<SalesOrderItemDTO> items, int branchId, int orderId)
        {
            var productIds = items.Select(i => i.product_id).ToList();

            var products = await dbContext.Products
                .Where(p => productIds.Contains(p.product_id))
                .ToDictionaryAsync(p => p.product_id);

            var inventories = await dbContext.Inventories
                .Where(i => productIds.Contains(i.product_id) && i.branch_id == branchId)
                .ToDictionaryAsync(i => i.product_id);

            decimal total = 0;
            var details = new List<SalesOrderDetail>();

            foreach (var item in items)
            {
                if (!products.ContainsKey(item.product_id))
                    return (0, null, "Product does not exist");

                if (!inventories.ContainsKey(item.product_id))
                    return (0, null, "Item not in inventory");

                var product = products[item.product_id];

<<<<<<< HEAD:InventorySystemBackend/Services/POSServices/InventoryService.cs
                if (inventories[item.product_id].product_qty < item.quantity)
                    return (0, null, $"Insufficient stock for {product.product_name}");

                // Subtract without explicitly commanding .Update()
                inventories[item.product_id].product_qty -= item.quantity;
=======
                var remainingQty = item.quantity;
>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54:InventorySystemBackend/Services/POSServices/POSInventoryService.cs

                var batchItems = await dbContext.InventoryBatchItems
                    .Include(b => b.InventoryBatch)
                    .Where(b =>
                        b.product_id == item.product_id &&
                        b.InventoryBatch.branch_id == branchId &&
                        b.quantity > 0)
                    .OrderBy(b => b.created_at)
                    .ToListAsync();

                var totalBatchQty = batchItems.Sum(b => b.quantity);

                if (totalBatchQty < item.quantity)
                    return (0, null, "Insufficient batch stock");

                int remainingQty = item.quantity;

                foreach (var batch in batchItems)
                {
                    if (remainingQty <= 0) break;

                    int deductAmount = Math.Min(batch.quantity, remainingQty);

                    // Subtract without explicitly commanding .Update()
                    batch.quantity -= deductAmount;
                    batch.InventoryBatch.quantity -= deductAmount;

                    remainingQty -= deductAmount;
                }

                total += (product.product_price * item.quantity);

                details.Add(new SalesOrderDetail
                {
                    sales_order_id = orderId,
                    product_id = item.product_id,
                    quantity = item.quantity,
                    unit_price = product.product_price
                });
            }

            return (total, details, null);
        }
    }
}