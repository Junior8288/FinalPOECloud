using System.ComponentModel.DataAnnotations;

namespace FinalCloud.Models
{
    public class Product
    {
        [Key]
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string ImageUrl { get; set; } = string.Empty;

        public ICollection<Order> OrderItems { get; set; } = new List<Order>();
    }
}
