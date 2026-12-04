using Microsoft.EntityFrameworkCore;

namespace E_Commerce_Website.Models
{
    public class MyDbContext : DbContext
    {
        public MyDbContext(DbContextOptions<MyDbContext> db) : base(db)
        {
        }

        public DbSet<Customer> tbl_customer { get; set; }
        public DbSet<Category> tbl_category { get; set; }
        public DbSet<Product> tbl_product { get; set; }
        public DbSet<Cart> tbl_cart { get; set; }
        public DbSet<Order> tbl_order { get; set; }
        public DbSet<Feedback> tbl_feedback { get; set; }
        public DbSet<Faq> tbl_faq { get; set; }
        public DbSet<SliderCard> tbl_slidercard { get; set; }
        public DbSet<WishlistItem> tbl_wishlist { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Product>().HasOne(p => p.Category).WithMany(c => c.Products).HasForeignKey(p => p.Cat_Id);

            modelBuilder.Entity<Order>().HasOne(o => o.Product).WithMany().HasForeignKey(o => o.Prod_id).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Order>().HasOne(o => o.Customer).WithMany().HasForeignKey(o => o.Cust_id).OnDelete(DeleteBehavior.Restrict);
        }
    }
}