using System.ComponentModel.DataAnnotations;

namespace FinalCloud.Models
{
    public class Customer
    {
        [Key]
        public int CustomersId { get; set; }
        public string CustomersName { get; set; } = string.Empty;
        public string CustomersEmail { get; set; } = string.Empty;
        public string CustomersPhone { get; set; } = string.Empty;

        public ICollection<Order> OrderItems { get; set; } = new List<Order>();
    }
}
