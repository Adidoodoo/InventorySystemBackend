namespace InventorySystemBackend.DTOs.RequestDTOs
{
    // 1. The new lightweight child DTO
    public class CreateRequestItemDTO
    {
        public int product_id { get; set; }
        public int requested_qty { get; set; }
    }

    public class CreateRequestDTO
    {
        public int product_id { get; set; }
        public int request_qty { get; set; }
        public string? request_message { get; set; }
        public int from_branch { get; set; }
        public int to_branch { get; set; }
        public string? delivery_type { get; set; }

        // 2. Replaced 'RequestItems' with our new DTO
        public List<CreateRequestItemDTO> items { get; set; } = new();
    }
}