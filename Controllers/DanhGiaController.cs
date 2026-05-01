using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NguyenHoangPhuocLoc_Baocao_VongTay.Models;
using System.Linq;
using System.Threading.Tasks;

namespace NguyenHoangPhuocLoc_Baocao_VongTay.Controllers
{
    [Authorize(Roles = "Admin")]
    public class DanhGiaController : Controller
    {
        private readonly QuanLyBanVongDeoTayContext _context;

        public DanhGiaController(QuanLyBanVongDeoTayContext context)
        {
            _context = context;
        }

        // Trang danh sách tất cả đánh giá
        public async Task<IActionResult> Index()
        {
            var reviews = await _context.Reviews
                .Include(r => r.Product)
                .Include(r => r.User)
                .OrderByDescending(r => r.ReviewDate)
                .ToListAsync();
            return View(reviews);
        }

        // Hàm xóa đánh giá trực tiếp từ Dashboard
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var review = await _context.Reviews.FindAsync(id);
            if (review != null)
            {
                _context.Reviews.Remove(review);
                await _context.SaveChangesAsync();
                TempData["Message"] = "Đã xóa đánh giá thành công!";
            }
            return RedirectToAction(nameof(Index));
        }

        // Hàm trả lời đánh giá của khách hàng
        [HttpPost]
        public async Task<IActionResult> Reply(int id, string adminReply)
        {
            var review = await _context.Reviews.FindAsync(id);
            if (review != null)
            {
                review.AdminReply = adminReply;
                await _context.SaveChangesAsync();
                TempData["Message"] = "Đã gửi phản hồi cho khách hàng thành công!";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}