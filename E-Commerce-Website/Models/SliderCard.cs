using System.ComponentModel.DataAnnotations;

namespace E_Commerce_Website.Models
{
    public class SliderCard
    {
        [Key]
        public Guid CardId { get; set; } = Guid.NewGuid();

        public string Kicker { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? CardImage { get; set; }
    }
}