using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("inventory_batch")]
    public class InventoryBatch
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int batch_id { get; set; }

        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public string? batch_display_id { get; set; }

        // 🔧 ADDED: Essential for EF Core since it's in your PostgreSQL table
        public int product_id { get; set; }

        public int branch_id { get; set; }

        // 🔧 FIXED: Added the missing quantity property for the POS deduction
        public int quantity { get; set; }

        // 🔧 ADDED: Essential for EF Core since it's in your PostgreSQL table
        public DateTime? expiry_date { get; set; }

        public DateTime created_at { get; set; } = DateTime.UtcNow;

        public int? delivery_id { get; set; }
        public DateTime? expiry_date { get; set; }

        [ForeignKey("delivery_id")]
        public virtual Delivery Delivery { get; set; }

        [ForeignKey("branch_id")]
        public virtual Branches Branch { get; set; }
<<<<<<< HEAD

        public virtual ICollection<InventoryBatchItems> InventoryBatchItems { get; set; }
=======
>>>>>>> 270b77617a1134fc06011c5a2339eb2feece5b54
    }
}