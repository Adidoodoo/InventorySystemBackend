namespace InventorySystemBackend.DTOs.InventoryDTOs
{
    public class DisplayInventoryDTO
    {
        public int product_id { get; set; }
        public string? product_display_id { get; set; }
        public string? product_name { get; set; }
        public string? product_type { get; set; }
        public string? product_note { get; set; }
        public string? product_gender { get; set; }
        public string? product_barcode { get; set; }
        public string? product_status { get; set; }
        public decimal product_price { get; set; }
        public string? product_image_url { get; set; }
        public DateTime product_date_created { get; set; }
        public string? branch_display_id { get; set; }
        public string? branch_name { get; set; }

        // Dynamic UI Counters
        public int product_qty { get; set; }
<<<<<<< HEAD
        public int total_units { get; set; }
        public int total_batches { get; set; }

        // 🔧 NEW: Nested list for the accordion dropdown
=======

>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54
        public List<BatchItemDTO> Batches { get; set; } = new List<BatchItemDTO>();
    }

    public class BatchItemDTO
    {
        public int batch_item_id { get; set; }
        public int batch_id { get; set; }
        public string? batch_display_id { get; set; }
        public string? branch_name { get; set; }
        public int quantity { get; set; }
        public DateTime date_received { get; set; }
        public DateTime? target_date { get; set; }
    }
}