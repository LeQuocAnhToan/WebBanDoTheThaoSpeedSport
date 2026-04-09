using DoAnLapTrinhWeb.Controllers; // Để dùng BaseAdminController
using DoAnLapTrinhWeb.Filters;
using DoAnLapTrinhWeb.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace DoAnLapTrinhWeb.Areas.Admin.Controllers
{
    [PhanQuyenKiemTra(MaQuyen = new int[] { RoleConst.QuanLy })]
    public class QuanLyDanhMucController : Controller
    {
        private ShopTheThao_Online1Entities db = new ShopTheThao_Online1Entities();

        // 1. DANH SÁCH (Trang chủ)
        public ActionResult Index()
        {
            ViewBag.Title = "Quản lý Danh Mục";
            ViewBag.Menu = "Products";
            var danhMucs = db.DanhMucs.OrderBy(dm => dm.maDM).ToList();
            return View(danhMucs);
        }

        // 2. TẠO MỚI (GET - Trả về Form trong Modal)
        public ActionResult Create()
        {
            return PartialView("_CreatePartial");
        }

        // 3. TẠO MỚI (POST - Xử lý JSON)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Create(DanhMuc model)
        {
            if (ModelState.IsValid)
            {
                // Kiểm tra trùng tên
                if (db.DanhMucs.Any(x => x.tenDM == model.tenDM))
                {
                    return Json(new { success = false, message = "Tên danh mục đã tồn tại!" });
                }

                db.DanhMucs.Add(model);
                db.SaveChanges();
                return Json(new { success = true, message = "Thêm danh mục thành công!" });
            }
            return Json(new { success = false, message = "Vui lòng kiểm tra lại thông tin." });
        }

        // 4. SỬA (GET - Trả về Form có dữ liệu)
        public ActionResult Edit(int id)
        {
            var item = db.DanhMucs.Find(id);
            if (item == null) return HttpNotFound();
            return PartialView("_EditPartial", item);
        }

        // 5. SỬA (POST - Xử lý JSON)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Edit(DanhMuc model)
        {
            if (ModelState.IsValid)
            {
                db.Entry(model).State = EntityState.Modified;
                db.SaveChanges();
                return Json(new { success = true, message = "Cập nhật thành công!" });
            }
            return Json(new { success = false, message = "Lỗi nhập liệu!" });
        }

        // 6. XÓA (POST - Xử lý JSON)
        [HttpPost]
        public JsonResult Delete(int id)
        {
            try
            {
                var item = db.DanhMucs.Find(id);
                if (item != null)
                {
                    db.DanhMucs.Remove(item);
                    db.SaveChanges();
                    return Json(new { success = true, message = "Đã xóa danh mục." });
                }
                return Json(new { success = false, message = "Không tìm thấy danh mục." });
            }
            catch (Exception)
            {
                // Lỗi này thường do danh mục đang có sản phẩm, không xóa được (Ràng buộc khóa ngoại)
                return Json(new { success = false, message = "Không thể xóa danh mục đang chứa sản phẩm!" });
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}