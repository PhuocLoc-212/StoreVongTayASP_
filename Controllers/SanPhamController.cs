using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Rendering; // <-- Đã thêm thư viện này cho Dropdown List
using NguyenHoangPhuocLoc_Baocao_VongTay.Models;

namespace NguyenHoangPhuocLoc_Baocao_VongTay.Controllers
{
    [Authorize(Roles = "Admin")]
    public class SanPhamController : Controller
    {
        private readonly QuanLyBanVongDeoTayContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public SanPhamController(QuanLyBanVongDeoTayContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }

        public async Task<IActionResult> Index()
        {
            // Lấy thêm thông tin Category để hiển thị ở bảng danh sách
            var products = await _context.Products.Include(p => p.Category).OrderByDescending(p => p.CreatedAt).ToListAsync();
            return View(products);
        }

        // --- GET: THÊM MỚI ---
        [HttpGet] 
        public IActionResult Create() 
        {
            // Lấy danh sách danh mục đưa ra giao diện
            ViewBag.CategoryId = new SelectList(_context.Categories, "CategoryId", "CategoryName");
            return View();
        }

        // --- POST: THÊM MỚI ---
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Product product, List<IFormFile> imageFiles)
        {
            ModelState.Remove("CreatedAt");
            ModelState.Remove("ProductId");
            ModelState.Remove("Category"); // Bỏ qua kiểm tra object Category

            if (ModelState.IsValid)
            {
                product.CreatedAt = DateTime.Now;
                string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "images", "products");
                if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                if (imageFiles != null && imageFiles.Count > 0)
                {
                    string uniqueId = Guid.NewGuid().ToString();
                    
                    var mainFile = imageFiles[0];
                    string mainFileName = uniqueId + Path.GetExtension(mainFile.FileName);
                    string mainFilePath = Path.Combine(uploadsFolder, mainFileName);
                    using (var fileStream = new FileStream(mainFilePath, FileMode.Create)) { await mainFile.CopyToAsync(fileStream); }
                    product.ImageUrl = "/images/products/" + mainFileName;

                    _context.Products.Add(product);
                    await _context.SaveChangesAsync();

                    for (int i = 1; i < imageFiles.Count; i++)
                    {
                        var subFile = imageFiles[i];
                        string subFileName = uniqueId + "_" + i + Path.GetExtension(subFile.FileName);
                        string subFilePath = Path.Combine(uploadsFolder, subFileName);
                        using (var fileStream = new FileStream(subFilePath, FileMode.Create)) { await subFile.CopyToAsync(fileStream); }

                        _context.ProductImages.Add(new ProductImage {
                            ProductId = product.ProductId,
                            ImageUrl = "/images/products/" + subFileName
                        });
                    }
                    await _context.SaveChangesAsync();
                }
                else
                {
                    product.ImageUrl = "/images/no-image.png";
                    _context.Products.Add(product);
                    await _context.SaveChangesAsync();
                }
                TempData["Success"] = "Đã thêm thiết kế mới thành công!";
                return RedirectToAction(nameof(Index));
            }
            
            ViewBag.CategoryId = new SelectList(_context.Categories, "CategoryId", "CategoryName", product.CategoryId);
            return View(product);
        }

        // --- GET: CHỈNH SỬA ---
        [HttpGet] 
        public async Task<IActionResult> Edit(int? id) 
        {
            if (id == null) return NotFound();
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();

            ViewBag.CategoryId = new SelectList(_context.Categories, "CategoryId", "CategoryName", product.CategoryId);
            return View(product);
        }

        // --- POST: CHỈNH SỬA ---
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Product product, List<IFormFile> imageFiles)
        {
            if (id != product.ProductId) return NotFound();
            ModelState.Remove("CreatedAt");
            ModelState.Remove("Category");

            if (ModelState.IsValid)
            {
                try
                {
                    var existingProduct = await _context.Products.AsNoTracking().FirstOrDefaultAsync(p => p.ProductId == id);
                    product.CreatedAt = existingProduct.CreatedAt;
                    product.ImageUrl = existingProduct.ImageUrl; 

                    if (imageFiles != null && imageFiles.Count > 0)
                    {
                        string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "images", "products");
                        string uniqueId = Guid.NewGuid().ToString();

                        var mainFile = imageFiles[0];
                        string mainFileName = uniqueId + Path.GetExtension(mainFile.FileName);
                        string mainFilePath = Path.Combine(uploadsFolder, mainFileName);
                        using (var fileStream = new FileStream(mainFilePath, FileMode.Create)) { await mainFile.CopyToAsync(fileStream); }
                        product.ImageUrl = "/images/products/" + mainFileName;

                        for (int i = 1; i < imageFiles.Count; i++)
                        {
                            var subFile = imageFiles[i];
                            string subFileName = uniqueId + "_" + i + Path.GetExtension(subFile.FileName);
                            string subFilePath = Path.Combine(uploadsFolder, subFileName);
                            using (var fileStream = new FileStream(subFilePath, FileMode.Create)) { await subFile.CopyToAsync(fileStream); }

                            _context.ProductImages.Add(new ProductImage {
                                ProductId = product.ProductId,
                                ImageUrl = "/images/products/" + subFileName
                            });
                        }
                    }

                    _context.Update(product);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Đã cập nhật thành công!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProductExists(product.ProductId)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            ViewBag.CategoryId = new SelectList(_context.Categories, "CategoryId", "CategoryName", product.CategoryId);
            return View(product);
        }

        public async Task<IActionResult> Delete(int id)
        {
            var product = await _context.Products.Include(p => p.ProductImages).FirstOrDefaultAsync(p => p.ProductId == id);
            if (product != null)
            {
                foreach(var img in product.ProductImages) {
                    string p = Path.Combine(_webHostEnvironment.WebRootPath, img.ImageUrl.TrimStart('/'));
                    if (System.IO.File.Exists(p)) System.IO.File.Delete(p);
                }
                string mainP = Path.Combine(_webHostEnvironment.WebRootPath, product.ImageUrl.TrimStart('/'));
                if (System.IO.File.Exists(mainP)) System.IO.File.Delete(mainP);

                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Đã xóa tác phẩm!";
            }
            return RedirectToAction(nameof(Index));
        }

        private bool ProductExists(int id) => _context.Products.Any(e => e.ProductId == id);
    }
}