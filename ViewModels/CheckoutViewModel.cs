using System.ComponentModel.DataAnnotations;
using MHMart.Models.Enums;

namespace MHMart.ViewModels;

public class CheckoutViewModel
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    [Display(Name = "Full Name")]
    public string ShippingName { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^(\+8801|8801|01)[3-9]\d{8}$", ErrorMessage = "Enter a valid Bangladeshi mobile number (e.g., 01712345678).")]
    [Display(Name = "Phone Number")]
    public string ShippingPhone { get; set; } = string.Empty;

    [Required]
    [StringLength(300, MinimumLength = 10)]
    [Display(Name = "Delivery Address")]
    public string ShippingAddress { get; set; } = string.Empty;

    [Required]
    [EnumDataType(typeof(DeliveryZone))]
    [Display(Name = "Delivery Zone")]
    public DeliveryZone DeliveryZone { get; set; } = DeliveryZone.InsideDhaka;

    [Required(ErrorMessage = "Please select a payment method.")]
    [Display(Name = "Payment Method")]
    public string PaymentMethod { get; set; } = "CashOnDelivery";

    public IReadOnlyList<CartItemViewModel> Items { get; set; } = Array.Empty<CartItemViewModel>();
    public decimal SubTotal { get; set; }
    public decimal InsideDhakaFee { get; set; }
    public decimal OutsideDhakaFee { get; set; }

    public decimal SelectedDeliveryFee => DeliveryZone == DeliveryZone.OutsideDhaka ? OutsideDhakaFee : InsideDhakaFee;
    public decimal GrandTotal => SubTotal + SelectedDeliveryFee;
    public int TotalItems => Items.Sum(i => i.Quantity);
}
