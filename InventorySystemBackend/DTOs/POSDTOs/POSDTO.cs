using System.Collections.Generic;

namespace InventorySystemBackend.DTOs.POSDTOs
{
    public class POSDTO
    {
        public string payment_method { get; set; } = string.Empty;
        public string? paymentMethod { get; set; }

        public decimal amount_paid { get; set; }
        public decimal amountPaid { get; set; }

        public string? reference_id { get; set; }
        public string? referenceId { get; set; }

        public int discount_id { get; set; }
        public int discountId { get; set; }

        public List<SalesOrderItemDTO> items { get; set; } = new();
    }
}