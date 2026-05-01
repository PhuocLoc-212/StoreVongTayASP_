using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NguyenHoangPhuocLoc_Baocao_VongTay.Models;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.IO;
using ClosedXML.Excel; // <-- Thư viện để xuất Excel

namespace NguyenHoangPhuocLoc_Baocao_VongTay.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ThongKeController : Controller
    {
        private readonly QuanLyBanVongDeoTayContext _context;

        public ThongKeController(QuanLyBanVongDeoTayContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate)
        {
            var ordersQuery = _context.Orders.Include(o => o.User).AsQueryable();

            if (fromDate.HasValue)
            {
                ordersQuery = ordersQuery.Where(o => o.OrderDate >= fromDate.Value.Date);
                ViewBag.FromDate = fromDate.Value.ToString("yyyy-MM-dd");
            }

            if (toDate.HasValue)
            {
                var endOfDay = toDate.Value.Date.AddDays(1).AddTicks(-1);
                ordersQuery = ordersQuery.Where(o => o.OrderDate <= endOfDay);
                ViewBag.ToDate = toDate.Value.ToString("yyyy-MM-dd");
            }

            var orders = await ordersQuery.OrderByDescending(o => o.OrderDate).ToListAsync();
            ViewBag.TotalOrders = orders.Count;
            ViewBag.TotalRevenue = orders.Where(o => o.Status == "Đã thanh toán" || o.Status == "Hoàn thành").Sum(o => o.TotalAmount);

            return View(orders);
        }

        // --- HÀM XUẤT EXCEL MỚI CỦA LỘC ĐÂY ---
        [HttpPost]
        public async Task<IActionResult> ExportExcel(DateTime? fromDate, DateTime? toDate)
        {
            var ordersQuery = _context.Orders.Include(o => o.User).AsQueryable();

            if (fromDate.HasValue)
                ordersQuery = ordersQuery.Where(o => o.OrderDate >= fromDate.Value.Date);
            if (toDate.HasValue)
                ordersQuery = ordersQuery.Where(o => o.OrderDate <= toDate.Value.Date.AddDays(1).AddTicks(-1));

            var orders = await ordersQuery.ToListAsync();

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Thống kê doanh thu");
                var currentRow = 1;

                // Tạo tiêu đề cột
                worksheet.Cell(currentRow, 1).Value = "Mã Đơn";
                worksheet.Cell(currentRow, 2).Value = "Khách Hàng";
                worksheet.Cell(currentRow, 3).Value = "Ngày Đặt";
                worksheet.Cell(currentRow, 4).Value = "Tổng Tiền (VNĐ)";
                worksheet.Cell(currentRow, 5).Value = "Phương Thức";
                worksheet.Cell(currentRow, 6).Value = "Trạng Thái";

                // Định dạng tiêu đề (In đậm + Màu nền)
                var headerRange = worksheet.Range("A1:F1");
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;

                // Đổ dữ liệu vào
                foreach (var order in orders)
                {
                    currentRow++;
                    worksheet.Cell(currentRow, 1).Value = order.OrderId;
                    worksheet.Cell(currentRow, 2).Value = order.User?.FullName ?? "Khách lẻ";
                    worksheet.Cell(currentRow, 3).Value = order.OrderDate?.ToString("dd/MM/yyyy HH:mm");
                    worksheet.Cell(currentRow, 4).Value = order.TotalAmount;
                    worksheet.Cell(currentRow, 5).Value = order.PaymentMethod;
                    worksheet.Cell(currentRow, 6).Value = order.Status;
                }

                worksheet.Columns().AdjustToContents(); // Tự động căn chỉnh độ rộng cột

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var content = stream.ToArray();
                    return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"BaoCaoDoanhThu_{DateTime.Now:yyyyMMdd}.xlsx");
                }
            }
        }
    }
}