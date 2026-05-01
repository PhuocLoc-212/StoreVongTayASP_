using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NguyenHoangPhuocLoc_Baocao_VongTay.Models;
using System.Linq;
using System.Threading.Tasks;

namespace NguyenHoangPhuocLoc_Baocao_VongTay.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        private readonly QuanLyBanVongDeoTayContext _context;

        public OrderController(QuanLyBanVongDeoTayContext context)
        {
            _context = context;
        }

        // 1. Danh sách đơn hàng của khách
        public async Task<IActionResult> Index()
        {
            var userName = User.Identity.Name;
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == userName || u.Email == userName || u.FullName == userName);

            if (user == null) return RedirectToAction("Login", "Account");

            var orders = await _context.Orders
                .Where(o => o.UserId == user.UserId)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(orders);
        }

        // 2. Xem chi tiết 1 đơn hàng cụ thể
        public async Task<IActionResult> Details(int id)
        {
            var userName = User.Identity.Name;
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == userName || u.Email == userName || u.FullName == userName);

            var order = await _context.Orders
                .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product)
                .FirstOrDefaultAsync(o => o.OrderId == id && o.UserId == user.UserId);

            if (order == null) return NotFound();

            return View(order);
        }

        // 3. Khách hàng tự hủy đơn (Khi còn ở trạng thái Chờ xử lý)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelOrder(int id)
        {
            var userName = User.Identity.Name;
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == userName || u.Email == userName || u.FullName == userName);

            if (user == null) return RedirectToAction("Login", "Account");

            var order = await _context.Orders
                .Include(o => o.OrderDetails)
                .FirstOrDefaultAsync(o => o.OrderId == id && o.UserId == user.UserId);

            if (order != null && (order.Status == "Chờ xử lý" || order.Status == "Chờ Xử Lý"))
            {
                // Cập nhật trạng thái
                order.Status = "Đã hủy";

                // Hoàn lại số lượng tồn kho cho sản phẩm
                foreach (var detail in order.OrderDetails)
                {
                    var product = await _context.Products.FindAsync(detail.ProductId);
                    if (product != null)
                    {
                        product.StockQuantity += detail.Quantity;
                        _context.Products.Update(product);
                    }
                }

                _context.Orders.Update(order);
                await _context.SaveChangesAsync();

                TempData["Success"] = $"Đã hủy thành công đơn hàng #{order.OrderId}!";
            }
            else
            {
                TempData["Error"] = "Không thể hủy đơn hàng này do đã được xử lý hoặc không tồn tại.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}