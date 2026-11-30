using E_Commerce_Website.DTO;
using E_Commerce_Website.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce_Website.Controllers
{
    public class ProductController : Controller
    {
        private readonly MyDbContext _context;

        public ProductController(MyDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        public IActionResult AddToCart(Guid productId)
        {
            var customerId = HttpContext.Session.GetString("CustomerId");

            if (string.IsNullOrEmpty(customerId))
            {
                TempData["Login"] = "Pehle login karein!";
                return RedirectToAction("Login", "Account");
            }

            return RedirectToAction("Checkout", new { id = productId });
        }
        [HttpGet]
        public async Task<IActionResult> Checkout(Guid id)
        {
            var customerId = HttpContext.Session.GetString("CustomerId");
            if (string.IsNullOrEmpty(customerId))
            {
                HttpContext.Session.SetString("PendingProductId", id.ToString());
                return RedirectToAction("Login", "Account");
            }

            var product = await _context.tbl_product
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.ProductId == id);

            if (product == null) return NotFound();

            ViewBag.Product = product;
            return View(new OrderDto { ProductId = product.ProductId, Quantity = 1 });
        }
        [HttpPost]
        public async Task<IActionResult> Checkout(OrderDto dto)
        {
            var customerIdStr = HttpContext.Session.GetString("CustomerId");
            if (string.IsNullOrEmpty(customerIdStr))
            {
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Checkout", "Product", new { id = dto.ProductId }) });
            }

            var product = await _context.tbl_product
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.ProductId == dto.ProductId);

            if (product == null) return NotFound();

            if (product.ProductStock <= 0)
            {
                TempData["Error"] = "This product is currently out of stock.";
                ViewBag.Product = product;
                return View(dto);
            }

            if (dto.Quantity > product.ProductStock)
            {
                ModelState.AddModelError("Quantity", $"Only {product.ProductStock} items available in stock.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Product = product;
                return View(dto);
            }

            decimal.TryParse(product.ProductPrice, out decimal singlePrice);

            var order = new Order
            {
                Prod_id = product.ProductId,
                Cust_id = Guid.Parse(customerIdStr),
                FullName = dto.FullName,
                Phone = dto.Phone,
                Address = dto.Address,
                Quantity = dto.Quantity,
                TotalAmount = singlePrice * dto.Quantity,
                PaymentMethod = dto.PaymentMethod,
                OrderStatus = "Pending"
            };

            product.ProductStock -= dto.Quantity;

            _context.tbl_order.Add(order);
            await _context.SaveChangesAsync();

            TempData["OrderSuccess"] = "Order placed successfully!";
            return RedirectToAction("MyOrders", "Product");
        }
        [HttpGet]
        public async Task<IActionResult> MyOrders()
        {
            var customerIdStr = HttpContext.Session.GetString("CustomerId");
            if (string.IsNullOrEmpty(customerIdStr))
            {
                return RedirectToAction("Login", "Account");
            }

            var customerId = Guid.Parse(customerIdStr);

            var orders = await _context.tbl_order.Include(o => o.Product).Where(o => o.Cust_id == customerId)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(orders);
        }
    }
}