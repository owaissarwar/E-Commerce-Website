using System.ComponentModel.DataAnnotations;

namespace E_Commerce_Website.DTO
{
    public class OrderDto
    {
        [Required]
        public Guid ProductId { get; set; }

        [Required(ErrorMessage = "Full Name is required.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Name must be between 3 and 100 characters.")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone Number is required.")]
        [RegularExpression(@"^03\d{9}$", ErrorMessage = "Enter a valid Pakistani number (e.g. 03001234567).")]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Delivery Address is required.")]
        [StringLength(300, MinimumLength = 10, ErrorMessage = "Please enter a complete delivery address.")]
        public string Address { get; set; } = string.Empty;

        [Range(1, 50, ErrorMessage = "Quantity must be between 1 and 50.")]
        public int Quantity { get; set; } = 1;

        public string PaymentMethod { get; set; } = "COD";
    }
}