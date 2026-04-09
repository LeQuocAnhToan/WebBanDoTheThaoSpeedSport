using DoAnLapTrinhWeb.Filters;
using DoAnLapTrinhWeb.Models;
using PagedList;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace DoAnLapTrinhWeb.Areas.Admin.Controllers
{
    [PhanQuyenKiemTra(MaQuyen = new int[] { RoleConst.QuanLy })]
    public class QuanLyBaoCaoController : Controller
    {
        private ShopTheThao_Online1Entities db = new ShopTheThao_Online1Entities();

        // 1. GIAO DIỆN CHÍNH
        public ActionResult Index()
        {
            ViewBag.Title = "Báo Cáo Thống Kê";
            ViewBag.Menu = "Reports"; // Để active menu
            return View();
        }

        // 2. API LẤY DỮ LIỆU BÁO CÁO (AJAX)
        [HttpPost]
        public JsonResult GetReportData(string fromDate, string toDate)
        {
            DateTime start, end;

            // Xử lý ngày tháng (Nếu không chọn thì mặc định lấy 30 ngày gần nhất)
            if (!DateTime.TryParse(fromDate, out start)) start = DateTime.Now.AddDays(-30);
            if (!DateTime.TryParse(toDate, out end)) end = DateTime.Now;

            // Đảm bảo lấy hết ngày cuối cùng (đến 23:59:59)
            end = end.Date.AddDays(1).AddTicks(-1);

            // A. Lấy danh sách đơn hàng ĐÃ GIAO trong khoảng thời gian
            var orders = db.DonHangs
                           .Where(d => d.ngayDat >= start && d.ngayDat <= end && d.trangThai == "Đã giao")
                           .ToList();

            // B. Tính toán số liệu tổng quan
            decimal totalRevenue = orders.Sum(o => o.tongTien);
            int totalOrders = orders.Count;

            // (Tính lợi nhuận ước tính: Doanh thu - Giá gốc)
            // Cần query sâu hơn vào chi tiết đơn hàng
            var orderDetails = db.ChiTietDonHangs
                                 .Where(ct => ct.DonHang.ngayDat >= start && ct.DonHang.ngayDat <= end && ct.DonHang.trangThai == "Đã giao")
                                 .Include(ct => ct.ChiTietSanPham)
                                 .ToList();

            decimal totalCost = orderDetails.Sum(ct => (ct.ChiTietSanPham.giaGoc ?? 0) * ct.soLuong);
            decimal totalProfit = totalRevenue - totalCost;

            // C. Dữ liệu biểu đồ Doanh Thu (theo ngày)
            var revenueByDate = orders
                .GroupBy(o => o.ngayDat.Value.Date)
                .Select(g => new {
                    Date = g.Key.ToString("dd/MM"),
                    Revenue = g.Sum(o => o.tongTien)
                })
                .OrderBy(x => x.Date)
                .ToList();

            // D. Dữ liệu Top 5 Sản phẩm bán chạy
            var topProducts = orderDetails
                .GroupBy(ct => ct.ChiTietSanPham.SanPham.tenSP)
                .Select(g => new {
                    Name = g.Key,
                    Quantity = g.Sum(ct => ct.soLuong),
                    Total = g.Sum(ct => ct.donGiaTaiThoiDiemMua * ct.soLuong)
                })
                .OrderByDescending(x => x.Quantity)
                .Take(5)
                .ToList();

            return Json(new
            {
                Revenue = totalRevenue,
                Orders = totalOrders,
                Profit = totalProfit,
                ChartLabels = revenueByDate.Select(x => x.Date),
                ChartData = revenueByDate.Select(x => x.Revenue),
                TopProducts = topProducts
            });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}