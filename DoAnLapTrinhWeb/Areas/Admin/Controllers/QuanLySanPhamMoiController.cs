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
    public class QuanLySanPhamMoiController : Controller
    {
        private ShopTheThao_Online1Entities db = new ShopTheThao_Online1Entities();

        // 1. DANH SÁCH (INDEX)
        public ActionResult Index(int? page, int? maTH)
        {
            ViewBag.Title = "Quản lý Sản Phẩm Mới";
            ViewBag.Menu = "Products";

            int pageSize = 10;
            int pageNumber = (page ?? 1);

            var query = db.SanPhams
                          .Include(s => s.DanhMuc)
                          .Include(s => s.ThuongHieu);

            if (maTH.HasValue)
            {
                query = query.Where(s => s.maTH == maTH);
                ViewBag.CurrentFilterTH = maTH;
            }

            // Sắp xếp giảm dần theo ID để thấy sản phẩm mới tạo lên đầu
            var listDaSapXep = query.OrderByDescending(s => s.maSP);

            return View(listDaSapXep.ToPagedList(pageNumber, pageSize));
        }

        // 2. TẠO MỚI (GET)
        public ActionResult Create()
        {
            ViewBag.maDM = new SelectList(db.DanhMucs, "maDM", "tenDM");
            ViewBag.maTH = new SelectList(db.ThuongHieux, "maTH", "tenTH");
            return PartialView("_CreatePartial");
        }

        // 3. TẠO MỚI (POST) - ĐÃ CẬP NHẬT FULL
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Create(SanPham model, decimal GiaBan, decimal? GiaGoc, string Size, string MauSac)
        {
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    if (ModelState.IsValid)
                    {

                        db.SanPhams.Add(model);
                        db.SaveChanges();

                        // B. Lưu Biến thể Con (Theo dữ liệu nhập)
                        ChiTietSanPham ct = new ChiTietSanPham();
                        ct.maSP = model.maSP;
                        ct.kichCo = Size;
                        ct.mauSac = MauSac;
                        ct.giaBan = GiaBan;
                        ct.giaGoc = GiaGoc;
                        ct.soLuongTon = 0;
                        ct.hinhAnhCT = "placeholder.jpg";

                        db.ChiTietSanPhams.Add(ct);
                        db.SaveChanges();

                        transaction.Commit();
                        return Json(new { success = true, message = "Thêm sản phẩm thành công!" });
                    }
                    return Json(new { success = false, message = "Vui lòng kiểm tra lại thông tin!" });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
                }
            }
        }

        // 4. SỬA (GET)
        public ActionResult Edit(int id)
        {
            var item = db.SanPhams.Find(id);
            if (item == null) return HttpNotFound();

            ViewBag.maDM = new SelectList(db.DanhMucs, "maDM", "tenDM", item.maDM);
            ViewBag.maTH = new SelectList(db.ThuongHieux, "maTH", "tenTH", item.maTH);

            // Lấy giá hiện tại để hiển thị lên form sửa
            var firstVariant = db.ChiTietSanPhams.FirstOrDefault(c => c.maSP == id);
            if (firstVariant != null)
            {
                ViewBag.GiaBanHienTai = (int)firstVariant.giaBan;
                ViewBag.GiaGocHienTai = (int)(firstVariant.giaGoc ?? 0);
            }
            else
            {
                ViewBag.GiaBanHienTai = 0;
                ViewBag.GiaGocHienTai = 0;
            }

            return PartialView("_EditPartial", item);
        }

        // 5. SỬA (POST) - CẬP NHẬT GIÁ
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Edit(SanPham model, decimal? GiaBanChung, decimal? GiaGocChung)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    // A. Cập nhật thông tin chung
                    var sp = db.SanPhams.Find(model.maSP);
                    sp.tenSP = model.tenSP;
                    sp.maDM = model.maDM;
                    sp.maTH = model.maTH;
                    sp.moTa = model.moTa;

                    // B. Cập nhật giá cho TOÀN BỘ biến thể (nếu có nhập giá mới)
                    if (GiaBanChung != null)
                    {
                        var listChiTiet = db.ChiTietSanPhams.Where(c => c.maSP == model.maSP).ToList();
                        foreach (var item in listChiTiet)
                        {
                            item.giaBan = (decimal)GiaBanChung;
                            if (GiaGocChung != null)
                            {
                                item.giaGoc = GiaGocChung;
                            }
                        }
                    }

                    db.SaveChanges();
                    return Json(new { success = true, message = "Cập nhật thành công!" });
                }
                return Json(new { success = false, message = "Lỗi nhập liệu!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }

        // 6. XÓA (POST)
        [HttpPost]
        public JsonResult Delete(int id)
        {
            try
            {
                var item = db.SanPhams.Find(id);
                if (item != null)
                {
                    // Xóa các chi tiết con trước (nếu cấu hình Cascade Delete trong SQL thì ko cần bước này)
                    var chiTiets = db.ChiTietSanPhams.Where(c => c.maSP == id).ToList();
                    db.ChiTietSanPhams.RemoveRange(chiTiets);

                    db.SanPhams.Remove(item);
                    db.SaveChanges();
                    return Json(new { success = true, message = "Đã xóa sản phẩm." });
                }
                return Json(new { success = false, message = "Không tìm thấy sản phẩm." });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Không thể xóa sản phẩm này (đang có dữ liệu liên quan)!" });
            }
        }

        // 7. CHI TIẾT
        public ActionResult Details(int id)
        {
            var item = db.SanPhams
                             .Include(s => s.DanhMuc)
                             .Include(s => s.ThuongHieu)
                             .Include(s => s.ChiTietSanPhams)
                             .FirstOrDefault(s => s.maSP == id);

            if (item == null) return HttpNotFound();

            return PartialView("_DetailsPartial", item);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}