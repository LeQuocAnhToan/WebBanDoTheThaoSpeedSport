using DoAnLapTrinhWeb.Filters;
using DoAnLapTrinhWeb.Models;
using PagedList;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace DoAnLapTrinhWeb.Areas.Admin.Controllers
{
    [PhanQuyenKiemTra(MaQuyen = new int[] { RoleConst.QuanLy | RoleConst.KyThuat })]
    public class QLSPTaiThuongMaiController : Controller
    {
        private ShopTheThao_Online1Entities db = new ShopTheThao_Online1Entities();

        // =============================================================
        // 1. DANH SÁCH (INDEX) - ĐÃ SỬA SẮP XẾP TĂNG DẦN
        // =============================================================
        public ActionResult Index(int? page)
        {
            ViewBag.Title = "Sản Phẩm Tái Thương Mại";
            ViewBag.Menu = "Products";

            int pageSize = 10;
            int pageNumber = (page ?? 1);

            var list = db.SanPhamDaQuaSuDungs
                         .Include(s => s.PhieuThuMua)
                         // --- THẦY ĐÃ SỬA DÒNG NÀY ---
                         // Dùng OrderBy (Tăng dần: 1, 2, 3...) thay vì OrderByDescending
                         .OrderBy(s => s.maSPDD)
                         // -----------------------------
                         .ToPagedList(pageNumber, pageSize);

            return View(list);
        }

        // 2. TẠO MỚI (GET)
        public ActionResult Create()
        {
            // Chỉ lấy các Phiếu Thu Mua đã "Hoàn tất" để tạo sản phẩm bán lại
            ViewBag.maPTM = new SelectList(db.PhieuThuMuas.Where(p => p.trangThai == "Hoàn tất"), "maPTM", "maPTM");
            return PartialView("_CreatePartial");
        }

        // 3. TẠO MỚI (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Create(SanPhamDaQuaSuDung model, HttpPostedFileBase fHinhAnh)
        {
            if (ModelState.IsValid)
            {
                // Xử lý ảnh
                if (fHinhAnh != null && fHinhAnh.ContentLength > 0)
                {
                    string fName = "used-" + DateTime.Now.Ticks + Path.GetExtension(fHinhAnh.FileName);
                    string fPath = Path.Combine(Server.MapPath("~/Images/sanpham/"), fName); // Em nhớ kiểm tra folder này có tồn tại chưa nhé
                    fHinhAnh.SaveAs(fPath);
                    model.hinhAnhMoi = fName;
                }
                else
                {
                    model.hinhAnhMoi = "placeholder.jpg"; // Ảnh mặc định nếu không up
                }

                model.soLuongTon = 1; // Hàng cũ mặc định là 1
                db.SanPhamDaQuaSuDungs.Add(model);
                db.SaveChanges();
                return Json(new { success = true, message = "Đã niêm yết sản phẩm cũ thành công!" });
            }
            return Json(new { success = false, message = "Vui lòng kiểm tra lại thông tin." });
        }

        // 4. SỬA (GET)
        public ActionResult Edit(int id)
        {
            var item = db.SanPhamDaQuaSuDungs.Find(id);
            if (item == null) return HttpNotFound();

            ViewBag.maPTM = new SelectList(db.PhieuThuMuas, "maPTM", "maPTM", item.maPTM);
            return PartialView("_EditPartial", item);
        }

        // 5. SỬA (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Edit(SanPhamDaQuaSuDung model, HttpPostedFileBase fHinhAnh)
        {
            if (ModelState.IsValid)
            {
                var existingItem = db.SanPhamDaQuaSuDungs.Find(model.maSPDD);
                if (existingItem == null) return Json(new { success = false, message = "Không tìm thấy!" });

                // Cập nhật thông tin
                existingItem.tenHienThi = model.tenHienThi;
                existingItem.moTaTinhTrang = model.moTaTinhTrang;
                existingItem.giaBanLai = model.giaBanLai;
                existingItem.soLuongTon = model.soLuongTon;

                // Xử lý ảnh mới (nếu có upload)
                if (fHinhAnh != null && fHinhAnh.ContentLength > 0)
                {
                    string fName = "used-" + DateTime.Now.Ticks + Path.GetExtension(fHinhAnh.FileName);
                    string fPath = Path.Combine(Server.MapPath("~/Images/sanpham/"), fName);
                    fHinhAnh.SaveAs(fPath);
                    existingItem.hinhAnhMoi = fName;
                }
                // Nếu không up ảnh mới thì giữ nguyên ảnh cũ (không cần else)

                db.SaveChanges();
                return Json(new { success = true, message = "Cập nhật thành công!" });
            }
            return Json(new { success = false, message = "Lỗi nhập liệu!" });
        }

        // 6. CHI TIẾT (GET)
        public ActionResult Details(int id)
        {
            var item = db.SanPhamDaQuaSuDungs
                         .Include(s => s.PhieuThuMua)
                         .Include(s => s.PhieuThuMua.SanPhamSoHuu)
                         .Include(s => s.PhieuThuMua.SanPhamSoHuu.ChiTietSanPham.SanPham) // Lấy tên gốc
                         .FirstOrDefault(s => s.maSPDD == id);

            if (item == null) return HttpNotFound();
            return PartialView("_DetailsPartial", item);
        }

        // 7. XÓA (POST)
        [HttpPost]
        public JsonResult Delete(int id)
        {
            try
            {
                var item = db.SanPhamDaQuaSuDungs.Find(id);
                if (item != null)
                {
                    db.SanPhamDaQuaSuDungs.Remove(item);
                    db.SaveChanges();
                    return Json(new { success = true, message = "Đã xóa sản phẩm." });
                }
                return Json(new { success = false, message = "Không tìm thấy sản phẩm." });
            }
            catch
            {
                return Json(new { success = false, message = "Lỗi xóa dữ liệu (Có thể sản phẩm đã có trong đơn hàng)." });
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}