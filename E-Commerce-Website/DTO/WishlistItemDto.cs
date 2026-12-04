using System.ComponentModel.DataAnnotations;

namespace E_Commerce_Website.DTO
{
    public class WishlistItemDto
    {
        public Guid WishlistId { get; set; }

        [Required]
        public Guid ProductId { get; set; }

        public string ProductName { get; set; } = string.Empty;
        public string ProductPrice { get; set; } = string.Empty;
        public string? ProductImage { get; set; }
        public int ProductStock { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}