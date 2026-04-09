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
    public class QuanLyKhuyenMaiController : Controller
    {
        private ShopTheThao_Online1Entities db = new ShopTheThao_Online1Entities();

        // 1. DANH SÁCH CÁC SẢN PHẨM ĐANG GIẢM GIÁ (Index)
        public ActionResult Index(int? page)
        {
            ViewBag.Title = "Quản lý Khuyến Mãi";
            ViewBag.Menu = "Products"; // Để menu active đúng chỗ

            int pageSize = 10;
            int pageNumber = (page ?? 1);

            // Logic: Lấy những sản phẩm có ít nhất 1 biến thể đang giảm giá (Giá bán < Giá gốc)
            var listSP = db.SanPhams
                           .Include(s => s.DanhMuc)
                           .Include(s => s.ThuongHieu)
                           .Where(s => s.ChiTietSanPhams.Any(ct => ct.giaGoc != null && ct.giaBan < ct.giaGoc))
                           .OrderByDescending(s => s.maSP)
                           .ToPagedList(pageNumber, pageSize);

            return View(listSP);
        }

        // 2. HIỂN THỊ MODAL THÊM KHUYẾN MÃI (GET)
        public ActionResult ThemKhuyenMai()
        {
            // Lấy danh sách sản phẩm để chọn
            ViewBag.maSP = new SelectList(db.SanPhams, "maSP", "tenSP");
            return PartialView("_ThemKhuyenMaiPartial");
        }

        // 3. XỬ LÝ ÁP DỤNG KHUYẾN MÃI (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult ThemKhuyenMai(int maSP, int phanTramGiam)
        {
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    // Lấy tất cả biến thể của sản phẩm đó (Size S, M, L...)
                    var listChiTiet = db.ChiTietSanPhams.Where(ct => ct.maSP == maSP).ToList();

                    if (listChiTiet.Count == 0)
                    {
                        return Json(new { success = false, message = "Sản phẩm này chưa có phiên bản giá nào để giảm!" });
                    }

                    foreach (var item in listChiTiet)
                    {
                        // Logic quan trọng:
                        // 1. Nếu chưa có Giá Gốc -> Gán Giá Gốc = Giá Bán hiện tại (để lưu mốc)
                        if (item.giaGoc == null || item.giaGoc == 0)
                        {
                            item.giaGoc = item.giaBan;
                        }

                        // 2. Tính lại Giá Bán mới = Giá Gốc * (100 - %)/100
                        // (Ép kiểu về decimal để tính tiền)
                        decimal giaGoc = item.giaGoc.Value;
                        decimal giaGiam = giaGoc * (decimal)phanTramGiam / 100;
                        item.giaBan = giaGoc - giaGiam;
                    }

                    db.SaveChanges();
                    transaction.Commit();

                    return Json(new { success = true, message = "Đã áp dụng giảm giá " + phanTramGiam + "% thành công!" });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    return Json(new { success = false, message = "Lỗi: " + ex.Message });
                }
            }
        }

        // 4. HỦY KHUYẾN MÃI (Về lại giá gốc)
        [HttpPost]
        public JsonResult HuyKhuyenMai(int id)
        {
            try
            {
                var listChiTiet = db.ChiTietSanPhams.Where(ct => ct.maSP == id).ToList();
                foreach (var item in listChiTiet)
                {
                    // Nếu đang có giá gốc -> Trả Giá Bán về bằng Giá Gốc
                    if (item.giaGoc != null && item.giaGoc > 0)
                    {
                        item.giaBan = (decimal)item.giaGoc;
                        // item.giaGoc = null; // (Tuỳ chọn: Có thể set null hoặc giữ nguyên để tham khảo)
                    }
                }
                db.SaveChanges();
                return Json(new { success = true, message = "Đã gỡ bỏ khuyến mãi sản phẩm này." });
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