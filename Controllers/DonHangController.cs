using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;
using NguyenHoangPhuocLoc_Baocao_VongTay.Models;

namespace NguyenHoangPhuocLoc_Baocao_VongTay.Controllers
{
    [Authorize(Roles = "Admin")]
    public class DonHangController : Controller
    {
        private readonly QuanLyBanVongDeoTayContext _context;

        public DonHangController(QuanLyBanVongDeoTayContext context)
        {
            _context = context;
        }

        // ==========================================
        // 1. DANH SÁCH ĐƠN HÀNG (Dữ liệu thật)
        // ==========================================
        public async Task<IActionResult> Index()
        {
            // Lấy danh sách đơn hàng. 
            // Dùng .Include(o => o.User) để EF Core tự động lấy luôn thông tin khách hàng ghép vào
            var orders = await _context.Orders
                .Include(o => o.User) 
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(orders);
        }

        // ==========================================
        // 2. CẬP NHẬT TRẠNG THÁI NHANH
        // ==========================================
        [HttpPost]
        public async Task<IActionResult> UpdateStatus(int orderId, string status)
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order != null)
            {
                order.Status = status;
                await _context.SaveChangesAsync();
                
                // Trả về thông báo thành công
                TempData["Success"] = $"Đã cập nhật đơn hàng #{orderId} thành '{status}'";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}