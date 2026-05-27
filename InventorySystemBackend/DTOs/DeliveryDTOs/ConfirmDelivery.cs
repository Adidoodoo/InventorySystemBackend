namespace InventorySystemBackend.DTOs.RequestDTOs
{
    public class ConfirmDeliveryDTO
    {
        public List<ReceivedItemDTO> receivedItems { get; set; }
        public string? generalRemarks { get; set; }
    }

    public class ReceivedItemDTO
    {
        public int request_item_id { get; set; }
        public int received_qty { get; set; }
        public string? remarks { get; set; }
    }
}