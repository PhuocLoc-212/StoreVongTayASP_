using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NguyenHoangPhuocLoc_Baocao_VongTay.Models;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using System.Collections.Generic;
using System;
using System.Security.Claims;

namespace NguyenHoangPhuocLoc_Baocao_VongTay.Controllers
{
    public class HomeController : Controller
    {
        private readonly QuanLyBanVongDeoTayContext _context;

        public HomeController(QuanLyBanVongDeoTayContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var products = await _context.Products.OrderByDescending(p => p.CreatedAt).Take(8).ToListAsync();
            return View(products);
        }

        public async Task<IActionResult> Products(string searchString, int? categoryId)
        {
            var products = _context.Products.Include(p => p.Category).AsQueryable();

            if (categoryId.HasValue)
            {
                products = products.Where(p => p.CategoryId == categoryId.Value);
                ViewBag.CurrentCategory = await _context.Categories.FindAsync(categoryId.Value);
            }

            if (!string.IsNullOrEmpty(searchString))
            {
                products = products.Where(s => s.ProductName.Contains(searchString));
                ViewBag.SearchString = searchString;
            }

            return View(await products.OrderByDescending(p => p.CreatedAt).ToListAsync());
        }

        public async Task<IActionResult> Details(int id)
        {
            var product = await _context.Products
                .Include(p => p.ProductImages)
                .FirstOrDefaultAsync(m => m.ProductId == id);

            if (product == null) return NotFound();

            // Lấy danh sách đánh giá
            ViewBag.Reviews = await _context.Reviews
                .Include(r => r.User)
                .Where(r => r.ProductId == id)
                .OrderByDescending(r => r.ReviewDate)
                .ToListAsync();

            // LẤY 4 SẢN PHẨM KHÁC (Bỏ lọc danh mục)
            ViewBag.RelatedProducts = await _context.Products
                .Where(p => p.ProductId != id)
                .OrderByDescending(p => p.CreatedAt)
                .Take(4)
                .ToListAsync();

            return View(product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PostReview(int productId, int rating, string content)
        {
            if (!User.Identity.IsAuthenticated) return RedirectToAction("Login", "Account");

            var userName = User.Identity.Name;
            var user = await _context.Users.FirstOrDefaultAsync(u => 
                u.Username == userName || 
                u.Email == userName || 
                u.FullName == userName);

            if (user == null)
            {
                var claimId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (claimId != null) {
                    user = await _context.Users.FirstOrDefaultAsync(u => u.Username == claimId);
                }
            }

            if (user != null)
            {
                var review = new Review
                {
                    ProductId = productId,
                    UserId = user.UserId,
                    Rating = (rating < 1) ? 5 : rating,
                    Comment = content ?? "",
                    ReviewDate = DateTime.Now
                };

                _context.Reviews.Add(review);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Details", new { id = productId });
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteReview(int id)
        {
            var review = await _context.Reviews.FindAsync(id);
            if (review != null)
            {
                int pId = review.ProductId ?? 0;
                _context.Reviews.Remove(review);
                await _context.SaveChangesAsync();
                return RedirectToAction("Details", new { id = pId });
            }
            return RedirectToAction("Index");
        }

        // CÁC TRANG TĨNH
        public IActionResult About()
        {
            return View();
        }

        public IActionResult Contact()
        {
            return View();
        }

        public IActionResult WarrantyPolicy()
        {
            return View();
        }

        public IActionResult SizeGuide()
        {
            return View();
        }
    }
}