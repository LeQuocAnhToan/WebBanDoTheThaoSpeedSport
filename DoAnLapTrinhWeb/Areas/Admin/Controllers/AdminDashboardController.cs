using DoAnLapTrinhWeb.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using DoAnLapTrinhWeb.Filters;

namespace DoAnLapTrinhWeb.Areas.Admin.Controllers
{
    [PhanQuyenKiemTra]
    public class AdminDashboardController : Controller
    {

        // GET: AdminDashboard
        private ShopTheThao_Online1Entities db = new ShopTheThao_Online1Entities();

        // Trang thông báo lỗi khi không có quyền truy cập
        public ActionResult LoiPhanQuyen()
        {
            return View();
        }
        // GET: Admin/Dashboard
        public ActionResult Index()
        {
            ViewBag.Title = "Tổng Quan";
            ViewBag.Menu = "Dashboard";

            DateTime firstDayOfMonth = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);

            decimal doanhThuThang = db.DonHangs
                                     .Where(d => d.ngayDat >= firstDayOfMonth &&
                                                (d.trangThai == "Đã giao" || d.trangThai == "Thành công"))
                                     .Sum(d => (decimal?)d.tongTien) ?? 0;

            ViewBag.DoanhThuThang = doanhThuThang;

            int donMoi = db.DonHangs.Count(d => d.trangThai == "Chờ xác nhận");
            ViewBag.DonMoi = donMoi;

            int thuMua = db.PhieuThuMuas.Count(p => p.trangThai == "Chờ định giá");
            ViewBag.ThuMua = thuMua;

            int baoHanh = db.PhieuBaoHanhs.Count(p => p.trangThai == "Chờ tiếp nhận");
            ViewBag.BaoHanh = baoHanh;

            ViewBag.TongKhachHang = db.KhachHangs.Count();
            ViewBag.TongSanPham = db.SanPhams.Count();

            return View();
        }

        [HttpGet]
        public JsonResult GetChartData()
        {
            // 1. Dữ liệu Biểu đồ Miền (Doanh thu từng ngày trong tháng này)
            var today = DateTime.Now;
            var startOfMonth = new DateTime(today.Year, today.Month, 1);
            var daysInMonth = DateTime.DaysInMonth(today.Year, today.Month);

            // Tạo danh sách tất cả các ngày trong tháng (1 -> 30/31)
            var allDays = Enumerable.Range(1, daysInMonth).Select(d => new DateTime(today.Year, today.Month, d)).ToList();

            // Lấy dữ liệu từ DB
            var revenueData = db.DonHangs
                .Where(d => d.ngayDat >= startOfMonth && d.trangThai == "Đã giao")
                .GroupBy(d => DbFunctions.TruncateTime(d.ngayDat)) // Nhóm theo ngày
                .Select(g => new {
                    Date = g.Key,
                    Total = g.Sum(x => (decimal?)x.tongTien) ?? 0
                }).ToList();

            // Ghép dữ liệu (Ngày nào không bán được thì set = 0)
            var areaChartData = allDays.GroupJoin(revenueData,
                d => d,
                r => r.Date,
                (d, r) => new {
                    Day = d.Day.ToString() + "/" + d.Month, // Label: 15/11
                    Revenue = r.FirstOrDefault()?.Total ?? 0 // Value: Tiền
                }).ToList();


            // 2. Dữ liệu Biểu đồ Tròn (Doanh thu theo Danh Mục)
            // Join: ChiTietDonHang -> ChiTietSanPham -> SanPham -> DanhMuc
            var pieChartData = db.ChiTietDonHangs
                .Where(ct => ct.DonHang.trangThai == "Đã giao")
                .GroupBy(ct => ct.ChiTietSanPham.SanPham.DanhMuc.tenDM)
                .Select(g => new {
                    Label = g.Key, // Tên danh mục (Áo, Giày...)
                    Value = g.Sum(x => (decimal?)x.donGiaTaiThoiDiemMua * x.soLuong) ?? 0
                })
                .OrderByDescending(x => x.Value) // Xếp danh mục bán chạy nhất lên đầu
                .Take(5) // Chỉ lấy Top 5 danh mục
                .ToList();

            return Json(new { AreaData = areaChartData, PieData = pieChartData }, JsonRequestBehavior.AllowGet);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}