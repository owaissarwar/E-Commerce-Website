using E_Commerce_Website.DTO;
using E_Commerce_Website.Helpers;
using E_Commerce_Website.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce_Website.Controllers
{
    public class ProductController : Controller
    {
        private readonly MyDbContext _context;
        private readonly EmailService _emailService;
        private readonly IConfiguration _config;

        public ProductController(MyDbContext context, EmailService emailService, IConfiguration config)
        {
            _context = context;
            _emailService = emailService;
            _config = config;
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
            var customerId = Guid.Parse(customerIdStr);

            var order = new Order
            {
                Prod_id = product.ProductId,
                Cust_id = customerId,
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

            try
            {
                var customer = await _context.tbl_customer.FirstOrDefaultAsync(c => c.CustomerId == customerId);
                var adminEmail = _config["EmailSettings:AdminEmail"];

                var orderSummaryHtml = $@"
                    <p><strong>Order ID:</strong> {order.OrderId}</p>
                    <p><strong>Customer Name:</strong> {order.FullName}</p>
                    <p><strong>Phone:</strong> {order.Phone}</p>
                    <p><strong>Product:</strong> {product.ProductName}</p>
                    <p><strong>Quantity:</strong> {order.Quantity}</p>
                    <p><strong>Total Amount:</strong> Rs. {order.TotalAmount}</p>
                    <p><strong>Payment Method:</strong> {order.PaymentMethod}</p>
                    <p><strong>Address:</strong> {order.Address}</p>
                    <p><strong>Status:</strong> {order.OrderStatus}</p>";

                if (customer != null && !string.IsNullOrWhiteSpace(customer.CustomerEmail))
                {
                    var customerBody = $@"
                        <h3>Assalam-o-Alaikum {order.FullName},</h3>
                        <p>Aapka order successfully place ho gaya hai. Order details neeche hain:</p>
                        {orderSummaryHtml}";

                    await _emailService.SendEmailAsync(
                        customer.CustomerEmail,
                        $"Order Confirmation - {order.OrderId}",
                        customerBody
                    );
                }

                if (!string.IsNullOrWhiteSpace(adminEmail))
                {
                    var adminBody = $@"
                        <h3>New Order Received!</h3>
                        <p>Ek naya order place hua hai. Details neeche hain:</p>
                        {orderSummaryHtml}";

                    await _emailService.SendEmailAsync(
                        adminEmail,
                        $"New Order Alert - {order.FullName} (Rs. {order.TotalAmount})",
                        adminBody
                    );
                }
            }
            catch
            {
            }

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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelOrder(Guid id)
        {
            var customerIdStr = HttpContext.Session.GetString("CustomerId");
            if (string.IsNullOrEmpty(customerIdStr))
            {
                return RedirectToAction("Login", "Account");
            }

            var customerId = Guid.Parse(customerIdStr);

            var order = await _context.tbl_order
                .Include(o => o.Product)
                .FirstOrDefaultAsync(o => o.OrderId == id && o.Cust_id == customerId);

            if (order == null)
            {
                return NotFound();
            }

            if (order.OrderStatus != "Pending")
            {
                TempData["OrderError"] = "Sirf Pending order hi cancel kiya ja sakta hai.";
                return RedirectToAction("MyOrders", "Product");
            }

            order.OrderStatus = "Cancelled";

            if (order.Product != null)
            {
                order.Product.ProductStock += order.Quantity;
            }

            await _context.SaveChangesAsync();

            TempData["OrderSuccess"] = "Order successfully cancel ho gaya aur stock wapas update ho gaya.";
            return RedirectToAction("MyOrders", "Product");
        }

        [HttpGet]
        public async Task<IActionResult> Wishlist()
        {
            var customerIdStr = HttpContext.Session.GetString("CustomerId");
            if (string.IsNullOrEmpty(customerIdStr))
            {
                return RedirectToAction("Login", "Account");
            }

            var customerId = Guid.Parse(customerIdStr);

            var items = await _context.tbl_wishlist
                .Include(w => w.Product)
                .Where(w => w.Cust_id == customerId)
                .OrderByDescending(w => w.CreatedAt)
                .Select(w => new WishlistItemDto
                {
                    WishlistId = w.WishlistId,
                    ProductId = w.ProductId,
                    ProductName = w.Product != null ? w.Product.ProductName : string.Empty,
                    ProductPrice = w.Product != null ? w.Product.ProductPrice : "0",
                    ProductImage = w.Product != null ? w.Product.ProductImage : null,
                    ProductStock = w.Product != null ? w.Product.ProductStock : 0,
                    CreatedAt = w.CreatedAt
                })
                .ToListAsync();

            return View(items);
        }

        [HttpGet]
        public async Task<IActionResult> ToggleWishlist(Guid id)
        {
            bool isAjax = Request.Headers["X-Requested-With"] == "XMLHttpRequest";

            var customerIdStr = HttpContext.Session.GetString("CustomerId");
            if (string.IsNullOrEmpty(customerIdStr))
            {
                var loginUrl = Url.Action("Login", "Account", new { returnUrl = Request.Headers["Referer"].ToString() });
                if (isAjax)
                {
                    return Unauthorized(new { redirectUrl = loginUrl });
                }
                return Redirect(loginUrl ?? "/Account/Login");
            }

            var customerId = Guid.Parse(customerIdStr);

            var existing = await _context.tbl_wishlist
                .FirstOrDefaultAsync(w => w.Cust_id == customerId && w.ProductId == id);

            bool isAdded;
            string message;

            if (existing != null)
            {
                _context.tbl_wishlist.Remove(existing);
                isAdded = false;
                message = "Product wishlist se remove ho gaya.";
            }
            else
            {
                var item = new WishlistItem
                {
                    WishlistId = Guid.NewGuid(),
                    Cust_id = customerId,
                    ProductId = id,
                    CreatedAt = DateTime.UtcNow
                };
                await _context.tbl_wishlist.AddAsync(item);
                isAdded = true;
                message = "Product aapki wishlist mein save ho gaya!";
            }

            await _context.SaveChangesAsync();
            int count = await _context.tbl_wishlist.CountAsync(w => w.Cust_id == customerId);

            if (isAjax)
            {
                return Json(new { success = true, added = isAdded, count = count, message = message });
            }

            TempData["WishlistMessage"] = message;
            var referer = Request.Headers["Referer"].ToString();
            if (!string.IsNullOrEmpty(referer))
            {
                return Redirect(referer);
            }

            return RedirectToAction(nameof(Wishlist));
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveFromWishlist(Guid id)
        {
            var customerIdStr = HttpContext.Session.GetString("CustomerId");
            if (string.IsNullOrEmpty(customerIdStr))
            {
                return RedirectToAction("Login", "Account");
            }

            var customerId = Guid.Parse(customerIdStr);

            var item = await _context.tbl_wishlist
                .FirstOrDefaultAsync(w => w.WishlistId == id && w.Cust_id == customerId);

            if (item != null)
            {
                _context.tbl_wishlist.Remove(item);
                await _context.SaveChangesAsync();
                TempData["WishlistMessage"] = "Item wishlist se remove ho gaya.";
            }

            return RedirectToAction(nameof(Wishlist));
        }
    }
}