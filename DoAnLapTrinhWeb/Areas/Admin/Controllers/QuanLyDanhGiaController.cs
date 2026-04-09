using DoAnLapTrinhWeb.Models;
using DoAnLapTrinhWeb.Filters; // Để dùng bộ lọc quyền
using PagedList;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace DoAnLapTrinhWeb.Areas.Admin.Controllers
{
    // Cấp quyền: Admin(7), Quản lý(1), Bán hàng(5)
    [PhanQuyenKiemTra(MaQuyen = new int[] { RoleConst.Admin, RoleConst.QuanLy, RoleConst.BanHang })]
    public class QuanLyDanhGiaController : Controller
    {
        private ShopTheThao_Online1Entities db = new ShopTheThao_Online1Entities();

        // 1. DANH SÁCH ĐÁNH GIÁ
        public ActionResult Index(int? page, string search, int? star)
        {
            ViewBag.Title = "Quản lý Đánh Giá";
            ViewBag.Menu = "Reviews"; // Đánh dấu menu Active

            // Lấy dữ liệu, Include Khách hàng và Sản phẩm để hiển thị tên
            var list = db.DanhGias
                         .Include(d => d.KhachHang)
                         .Include(d => d.SanPham)
                         .AsQueryable();

            // Lọc theo nội dung hoặc tên khách
            if (!string.IsNullOrEmpty(search))
            {
                list = list.Where(d => d.noiDung.Contains(search) || d.KhachHang.hoTen.Contains(search));
                ViewBag.Search = search;
            }

            // Lọc theo số sao (Nếu chọn dropdown 1-5 sao)
            if (star != null)
            {
                list = list.Where(d => d.soSao == star);
                ViewBag.Star = star;
            }

            // Sắp xếp: Đánh giá mới nhất lên đầu
            list = list.OrderByDescending(d => d.ngayGui);

            int pageSize = 10;
            int pageNumber = (page ?? 1);

            return View(list.ToPagedList(pageNumber, pageSize));
        }

        // 2. XÓA ĐÁNH GIÁ (SPAM/TỤC TĨU)
        // Chỉ cho Admin(7) và Quản lý(1) xóa. Bán hàng(5) chỉ được xem.
        [HttpPost]
        public JsonResult Delete(int id)
        {
            try
            {
                // Check quyền xóa
                int quyen = int.Parse(Session["MaPQ"].ToString());
                if (quyen == RoleConst.BanHang) // Nhân viên bán hàng không được xóa
                {
                    return Json(new { success = false, message = "Bạn không có quyền xóa đánh giá!" });
                }

                var item = db.DanhGias.Find(id);
                if (item != null)
                {
                    db.DanhGias.Remove(item);
                    db.SaveChanges();
                    return Json(new { success = true, message = "Đã xóa đánh giá này." });
                }
                return Json(new { success = false, message = "Không tìm thấy dữ liệu." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}