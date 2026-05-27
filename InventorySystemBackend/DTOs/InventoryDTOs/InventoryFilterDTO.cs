namespace InventorySystemBackend.DTOs.InventoryDTOs
{
    public class InventoryFilterDTO
    {
        public string? ProductName { get; set; }
        public string? ProductType { get; set; }
        public string? ProductGender { get; set; }
        public string? ProductStatus { get; set; }
        public string? SearchQuery { get; set; }
        public string? BranchDisplayId { get; set; }
        public int Page { get; set; } = 1;
        public int PageCount { get; set; } = 10;

    }
}