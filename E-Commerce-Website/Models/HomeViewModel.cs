namespace E_Commerce_Website.Models
{
    public class HomeViewModel
    {
        public List<Category> Categories { get; set; }
        public List<Product> Products { get; set; }
        public List<SliderCard> SliderCards { get; set; } = new();
    }
}