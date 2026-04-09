using DoAnLapTrinhWeb.Filters;
using DoAnLapTrinhWeb.Models;
using PagedList;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace DoAnLapTrinhWeb.Areas.Admin.Controllers
{
    [PhanQuyenKiemTra(MaQuyen = new int[] { RoleConst.QuanLy | RoleConst.BanHang})]
    public class QuanLyKhachHangController : Controller
    {
        private ShopTheThao_Online1Entities db = new ShopTheThao_Online1Entities();

        // 1. DANH SÁCH KHÁCH HÀNG
        public ActionResult Index(int? page)
        {
            ViewBag.Title = "Quản lý Khách Hàng";
            ViewBag.Menu = "Customers"; // Đặt tên này để Active menu bên trái (nếu em dùng layout thầy gửi)

            int pageSize = 10;
            int pageNumber = (page ?? 1);

            var list = db.KhachHangs
                         .OrderBy(k => k.maKH) // Sắp xếp ID tăng dần (1 -> Hết)
                         .ToPagedList(pageNumber, pageSize);

            return View(list);
        }
        public ActionResult Details(int id)
        {
            var kh = db.KhachHangs.Find(id);
            if (kh == null) return HttpNotFound();

            // Tính toán thêm số liệu để hiển thị cho Sales xem
            var danhSachDon = db.DonHangs.Where(d => d.maKH == id).ToList();

            ViewBag.SoLuongDonHang = danhSachDon.Count;
            // Tính tổng tiền (nếu null thì bằng 0)
            ViewBag.TongChiTieu = danhSachDon.Sum(d => d.tongTien);

            // Lấy đơn hàng mới nhất
            var donMoiNhat = danhSachDon.OrderByDescending(d => d.ngayDat).FirstOrDefault();
            ViewBag.NgayMuaGanNhat = donMoiNhat != null ? donMoiNhat.ngayDat : null;

            return PartialView("_DetailsPartial", kh);
        }


        // 2. KHÓA / MỞ KHÓA (AJAX)
        [HttpPost]
        public JsonResult ToggleStatus(int id)
        {
            try
            {
                var item = db.KhachHangs.Find(id);
                if (item != null)
                {
                    // Đảo ngược trạng thái
                    if (item.trangThai == "Hoạt động")
                    {
                        item.trangThai = "Bị khóa";
                    }
                    else
                    {
                        item.trangThai = "Hoạt động";
                    }

                    db.SaveChanges();
                    return Json(new { success = true, message = $"Đã cập nhật trạng thái thành: {item.trangThai}" });
                }
                return Json(new { success = false, message = "Không tìm thấy khách hàng." });
            }
            catch (Exception ex)
            {
                // Bắt lỗi nếu có sự cố Database
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }

        // Hàm hủy kết nối database khi xong việc (Tránh tốn tài nguyên server)
        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}