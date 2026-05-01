using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using NguyenHoangPhuocLoc_Baocao_VongTay.Models;
using NguyenHoangPhuocLoc_Baocao_VongTay.Models.ViewModels;
using NguyenHoangPhuocLoc_Baocao_VongTay.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace NguyenHoangPhuocLoc_Baocao_VongTay.Controllers
{
    public class CartController : Controller
    {
        private readonly QuanLyBanVongDeoTayContext _context;

        public CartController(QuanLyBanVongDeoTayContext context)
        {
            _context = context;
        }

        public List<CartItem> GetCartItems()
        {
            var cart = HttpContext.Session.Get<List<CartItem>>("GioHang");
            return cart ?? new List<CartItem>();
        }

        public IActionResult Index()
        {
            return View(GetCartItems());
        }

        [HttpPost]
        [Authorize]
        public IActionResult AddToCart(int productId, int quantity, bool buyNow = false)
        {
            var cart = GetCartItems();
            var item = cart.FirstOrDefault(p => p.ProductId == productId);

            if (item == null)
            {
                var product = _context.Products.Find(productId);
                if (product != null)
                {
                    cart.Add(new CartItem {
                        ProductId = productId,
                        ProductName = product.ProductName,
                        Price = product.Price,
                        ImageUrl = product.ImageUrl,
                        Quantity = quantity
                    });
                }
            }
            else
            {
                item.Quantity += quantity;
            }

            HttpContext.Session.Set("GioHang", cart);

            if (buyNow)
            {
                return RedirectToAction("Checkout");
            }

            return RedirectToAction("Index");
        }

        [Authorize]
        public IActionResult RemoveItem(int id)
        {
            var cart = GetCartItems();
            var item = cart.FirstOrDefault(p => p.ProductId == id);
            if (item != null) cart.Remove(item);

            HttpContext.Session.Set("GioHang", cart);
            return RedirectToAction("Index");
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Checkout()
        {
            var cart = GetCartItems();
            if (cart.Count == 0) return RedirectToAction("Index");

            var userName = User.Identity.Name;
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == userName || u.Email == userName || u.FullName == userName);

            var vm = new CheckoutVM
            {
                FullName = user?.FullName,
                Phone = user?.Phone,
                Address = user?.Address,
                CartItems = cart,
                TotalAmount = cart.Sum(c => c.Quantity * c.Price)
            };

            string usernameInfo = User.Identity?.Name ?? "KhachHang";
            ViewBag.TotalAmount = vm.TotalAmount;
            ViewBag.OrderInfo = $"Thanh toan don hang {usernameInfo}";

            return View(vm);
        }
// HÀM CẬP NHẬT SỐ LƯỢNG (CỘNG/TRỪ)
        [HttpPost]
        [Authorize]
        public IActionResult UpdateQuantity(int productId, int quantity)
        {
            var cart = GetCartItems();
            var item = cart.FirstOrDefault(p => p.ProductId == productId);

            if (item != null)
            {
                if (quantity <= 0)
                {
                    // Nếu bấm trừ về 0 thì xóa luôn sản phẩm khỏi giỏ
                    cart.Remove(item); 
                }
                else
                {
                    // Cập nhật số lượng mới
                    item.Quantity = quantity;
                }
                HttpContext.Session.Set("GioHang", cart);
            }

            // Xong xuôi thì load lại trang giỏ hàng
            return RedirectToAction("Index");
        }
        [Authorize]
[HttpPost]
public IActionResult ApplyDiscount(string code)
{
    var cart = GetCartItems();
    decimal total = cart.Sum(c => c.Quantity * c.Price);
    decimal discount = 0;

    // Kiểm tra mã đặc biệt PhuocLoc
    if (code == "PhuocLoc")
    {
        discount = total * 0.2m; // Giảm 20%
    }

    return Json(new { 
        success = discount > 0, 
        discountAmount = discount, 
        finalTotal = total - discount,
        message = discount > 0 ? "Áp dụng mã thành công!" : "Mã giảm giá không hợp lệ."
    });
}

[HttpPost]
[Authorize]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Checkout(CheckoutVM model)
{
    var cart = GetCartItems();
    if (cart == null || cart.Count == 0) return RedirectToAction("Index");

    var userName = User.Identity?.Name;
    var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == userName || u.Email == userName || u.FullName == userName);

    if (user != null)
    {
        decimal total = cart.Sum(c => c.Quantity * c.Price);
        decimal discount = (model.DiscountCode == "PhuocLoc") ? total * 0.2m : 0;
        decimal finalAmount = total - discount;

        var order = new Order
        {
            UserId = user.UserId,
            OrderDate = DateTime.Now,
            TotalAmount = finalAmount,
            PaymentMethod = model.PaymentMethod,
            Status = model.PaymentMethod == "QR Code" ? "Đã thanh toán" : "Chờ xử lý"
        };

        _context.Orders.Add(order);
        await _context.SaveChangesAsync();

        foreach (var item in cart)
        {
            _context.OrderDetails.Add(new OrderDetail
            {
                OrderId = order.OrderId,
                ProductId = item.ProductId,
                Quantity = item.Quantity,
                UnitPrice = item.Price
            });
        }
        await _context.SaveChangesAsync();
        HttpContext.Session.Remove("GioHang");

        return RedirectToAction("Success", new { id = order.OrderId });
    }
    return RedirectToAction("Index");
}

        [Authorize]
        public IActionResult Success(int id)
        {
            ViewBag.OrderId = id;
            return View();
        }
    }
}