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
    [PhanQuyenKiemTra(MaQuyen = new int[] { RoleConst.QuanLy })]
    public class QuanLyThuongHieuController : Controller
    {
        private ShopTheThao_Online1Entities db = new ShopTheThao_Online1Entities();

        // 1. DANH SÁCH
        public ActionResult Index(int? page)
        {
            ViewBag.Title = "Quản lý Thương Hiệu";
            ViewBag.Menu = "Catalog"; // Gom vào nhóm Kho & Sản phẩm

            int pageSize = 10;
            int pageNumber = (page ?? 1);

            var list = db.ThuongHieux.OrderBy(t => t.maTH).ToPagedList(pageNumber, pageSize);
            return View(list);
        }

        // 2. TẠO MỚI (GET)
        public ActionResult Create()
        {
            return PartialView("_CreatePartial");
        }

        // 3. TẠO MỚI (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Create(ThuongHieu model)
        {
            if (ModelState.IsValid)
            {
                // Kiểm tra trùng tên
                if (db.ThuongHieux.Any(x => x.tenTH.ToLower() == model.tenTH.ToLower()))
                    return Json(new { success = false, message = "Tên thương hiệu này đã tồn tại!" });

                db.ThuongHieux.Add(model);
                db.SaveChanges();
                return Json(new { success = true, message = "Thêm thương hiệu thành công!" });
            }
            return Json(new { success = false, message = "Vui lòng nhập đầy đủ thông tin." });
        }

        // 4. SỬA (GET)
        public ActionResult Edit(int id)
        {
            var item = db.ThuongHieux.Find(id);
            if (item == null) return HttpNotFound();
            return PartialView("_EditPartial", item);
        }

        // 5. SỬA (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Edit(ThuongHieu model)
        {
            if (ModelState.IsValid)
            {
                var item = db.ThuongHieux.Find(model.maTH);
                if (item != null)
                {
                    item.tenTH = model.tenTH;
                    item.xuatXu = model.xuatXu;
                    db.SaveChanges();
                    return Json(new { success = true, message = "Cập nhật thành công!" });
                }
            }
            return Json(new { success = false, message = "Lỗi nhập liệu." });
        }

        // 6. XÓA (POST)
        [HttpPost]
        public JsonResult Delete(int id)
        {
            try
            {
                var item = db.ThuongHieux.Find(id);
                if (item != null)
                {
                    // Kiểm tra ràng buộc: Nếu thương hiệu này đang có sản phẩm thì không cho xóa
                    if (item.SanPhams.Count > 0)
                    {
                        return Json(new { success = false, message = $"Không thể xóa! Thương hiệu này đang có {item.SanPhams.Count} sản phẩm." });
                    }

                    db.ThuongHieux.Remove(item);
                    db.SaveChanges();
                    return Json(new { success = true, message = "Đã xóa thương hiệu." });
                }
                return Json(new { success = false, message = "Không tìm thấy." });
            }
            catch
            {
                return Json(new { success = false, message = "Lỗi hệ thống." });
            }
        }
    }
}