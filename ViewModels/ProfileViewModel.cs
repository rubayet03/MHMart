using System.ComponentModel.DataAnnotations;

namespace MHMart.ViewModels
{
    public class ProfileViewModel
    {
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 2)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [RegularExpression(@"^(\+8801|8801|01)[3-9]\d{8}$", ErrorMessage = "Enter a valid Bangladeshi mobile number (e.g., 01712345678).")]
        [Display(Name = "Phone Number")]
        public string PhoneNumber { get; set; } = string.Empty;

        [StringLength(300)]
        [Display(Name = "Default Shipping Address")]
        public string? DefaultShippingAddress { get; set; }
    }
}
