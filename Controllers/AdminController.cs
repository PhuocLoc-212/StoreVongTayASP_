using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using NguyenHoangPhuocLoc_Baocao_VongTay.Models;

namespace NguyenHoangPhuocLoc_Baocao_VongTay.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly QuanLyBanVongDeoTayContext _context;

        public AdminController(QuanLyBanVongDeoTayContext context)
        {
            _context = context;
        }

        // ==========================================
        // 1. TRANG TỔNG QUAN (DASHBOARD)
        // ==========================================
        public async Task<IActionResult> Index()
        {
            // Lấy các con số thống kê thực tế từ CSDL
            ViewBag.TotalProducts = await _context.Products.CountAsync();
            ViewBag.TotalCustomers = await _context.Users.CountAsync();
            ViewBag.TotalOrders = await _context.Orders.CountAsync();
            
            // Tính tổng doanh thu từ các đơn hàng đã "Hoàn thành"
            // Dùng (decimal?) để tránh lỗi nếu chưa có đơn hàng nào
            ViewBag.TotalRevenue = await _context.Orders
                .Where(o => o.Status == "Hoàn thành")
                .SumAsync(o => (decimal?)o.TotalAmount) ?? 0;

            // Lấy 5 đơn hàng mới nhất để hiển thị bảng xử lý nhanh trên Dashboard
            var recentOrders = await _context.Orders
                .Include(o => o.User)
                .OrderByDescending(o => o.OrderDate)
                .Take(5)
                .ToListAsync();

            return View(recentOrders);
        }

        // ==========================================
        // 2. TÍNH NĂNG XUẤT FILE EXCEL
        // ==========================================
        public async Task<IActionResult> ExportExcel()
        {
            var products = await _context.Products.OrderByDescending(p => p.CreatedAt).ToListAsync();

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("ThongKe_SanPham");
                var currentRow = 1;

                worksheet.Cell(currentRow, 1).Value = "Mã SP";
                worksheet.Cell(currentRow, 2).Value = "Tên Tác Phẩm";
                worksheet.Cell(currentRow, 3).Value = "Giá Bán (VNĐ)";
                worksheet.Cell(currentRow, 4).Value = "Tồn Kho";
                worksheet.Cell(currentRow, 5).Value = "Ngày Thêm";

                worksheet.Range("A1:E1").Style.Font.Bold = true;
                worksheet.Range("A1:E1").Style.Fill.BackgroundColor = XLColor.FromHtml("#9b3f26");
                worksheet.Range("A1:E1").Style.Font.FontColor = XLColor.White;

                foreach (var item in products)
                {
                    currentRow++;
                    worksheet.Cell(currentRow, 1).Value = item.ProductId;
                    worksheet.Cell(currentRow, 2).Value = item.ProductName;
                    worksheet.Cell(currentRow, 3).Value = item.Price;
                    worksheet.Cell(currentRow, 4).Value = item.StockQuantity;
                    worksheet.Cell(currentRow, 5).Value = item.CreatedAt?.ToString("dd/MM/yyyy HH:mm");
                }

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var content = stream.ToArray();
                    string fileName = $"BaoCao_StoreVongTay_{DateTime.Now:ddMMyyyy}.xlsx";
                    return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
                }
            }
        }

        // ==========================================
        // 3. QUẢN LÝ SẢN PHẨM
        // ==========================================
        public IActionResult Products()
        {
            var products = _context.Products.OrderByDescending(p => p.ProductId).ToList();
            return View(products);
        }

        public IActionResult CreateProduct()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateProduct(Product product, IFormFile mainImage, IFormFile subImage1, IFormFile subImage2)
        {
            ModelState.Remove("CreatedAt");
            ModelState.Remove("ProductId");
            ModelState.Remove("ProductID");

            if (ModelState.IsValid)
            {
                var uploadPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "products");
                if (!Directory.Exists(uploadPath)) Directory.CreateDirectory(uploadPath);

                if (mainImage != null && mainImage.Length > 0)
                {
                    var extension = Path.GetExtension(mainImage.FileName);
                    var baseName = Path.GetFileNameWithoutExtension(mainImage.FileName) + "_" + DateTime.Now.Ticks;
                    
                    var mainFileName = baseName + extension;
                    var mainPath = Path.Combine(uploadPath, mainFileName);

                    using (var stream = new FileStream(mainPath, FileMode.Create))
                    {
                        await mainImage.CopyToAsync(stream);
                    }
                    product.ImageUrl = "/images/products/" + mainFileName;

                    // Xử lý ảnh phụ 1
                    if (subImage1 != null && subImage1.Length > 0)
                    {
                        var subPath1 = Path.Combine(uploadPath, baseName + "_1" + extension);
                        using (var stream = new FileStream(subPath1, FileMode.Create)) { await subImage1.CopyToAsync(stream); }
                    }
                    // Xử lý ảnh phụ 2
                    if (subImage2 != null && subImage2.Length > 0)
                    {
                        var subPath2 = Path.Combine(uploadPath, baseName + "_2" + extension);
                        using (var stream = new FileStream(subPath2, FileMode.Create)) { await subImage2.CopyToAsync(stream); }
                    }
                }

                product.CreatedAt = DateTime.Now;
                _context.Products.Add(product);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Products));
            }
            return View(product);
        }

        // ==========================================
        // 4. QUẢN LÝ ĐƠN HÀNG
        // ==========================================
        public async Task<IActionResult> Orders()
        {
            var orders = await _context.Orders
                .Include(o => o.User) 
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();
            return View(orders);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateOrderStatus(int orderId, string status)
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order != null)
            {
                order.Status = status;
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Đã cập nhật trạng thái đơn hàng #{orderId}!";
            }
            return RedirectToAction(nameof(Orders));
        }

        // ==========================================
        // 5. QUẢN LÝ KHÁCH HÀNG
        // ==========================================
        public async Task<IActionResult> Customers()
        {
            var users = await _context.Users.OrderByDescending(u => u.UserId).ToListAsync();
            return View(users);
        }

        [HttpPost]
        public async Task<IActionResult> ToggleUserStatus(int userId)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user != null)
            {
                user.IsActive = !user.IsActive; 
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Đã cập nhật trạng thái tài khoản {user.FullName}!";
            }
            return RedirectToAction(nameof(Customers));
        }

        // ==========================================
        // 6. TRANG THỐNG KÊ CHI TIẾT
        // ==========================================
        public async Task<IActionResult> ThongKe()
        {
            var products = await _context.Products.OrderByDescending(p => p.CreatedAt).ToListAsync();
            ViewBag.TongGiaTriKho = products.Sum(p => (decimal?)(p.Price * p.StockQuantity)) ?? 0;
            ViewBag.SanPhamSapHet = products.Count(p => p.StockQuantity < 5);
            return View(products);
        }
    }
}