using System.ComponentModel.DataAnnotations;

namespace E_Commerce.Dtos.UserDto
{
    public class CheckOutDto
    {
        [EmailAddress,Required]
        public string Email {  get; set; }
        [Required]
        public string FullName { get; set; }
        [Required]
        public string PhoneNumber { get; set; }
        public string? SecondaryPhoneNumber { get; set; }  // Optional - explicitly nullable
        [Required]
        public string Street { get; set; }
        [Required]
        public string Building { get; set; }
        [Required]
        public string Apartment { get; set; }

        [Required]
        public string Neighborhood { get; set; }  // NEW
        public int? GovernorateId { get; set; }  // For shipping calculation

        [Required]
        public string PaymentMethod { get; set; } = "Paymob";  // "CashOnDelivery" or "Paymob"
    }
}
