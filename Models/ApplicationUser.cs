using Microsoft.AspNetCore.Identity;

namespace MHMart.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;
         public string? DefaultShippingAddress { get; set; }
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
        public ICollection<Order> Orders { get; set; } = new List<Order>();
    }
}
