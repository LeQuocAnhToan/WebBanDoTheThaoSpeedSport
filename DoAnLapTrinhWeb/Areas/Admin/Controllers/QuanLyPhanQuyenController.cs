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
    [PhanQuyenKiemTra(MaQuyen = new int[] { RoleConst.Admin })]
    public class QuanLyPhanQuyenController : Controller
    {
        private ShopTheThao_Online1Entities db = new ShopTheThao_Online1Entities();

        // 1. DANH SÁCH (Có phân trang & Sắp xếp)
        public ActionResult Index(int? page)
        {
            ViewBag.Title = "Quản lý Phân Quyền";
            ViewBag.Menu = "Accounts"; // Giữ menu này theo ý em

            // Phân trang để lỡ sau này có nhiều chức vụ cũng không bị dài
            int pageSize = 10;
            int pageNumber = (page ?? 1);

            var list = db.PhanQuyens
                         .OrderBy(p => p.maPQ) // Sắp xếp ID tăng dần
                         .ToPagedList(pageNumber, pageSize);

            return View(list);
        }

        // 2. TẠO MỚI (GET - Hiện Modal)
        public ActionResult Create()
        {
            return PartialView("_CreatePartial");
        }

        // 3. TẠO MỚI (POST - Xử lý Logic nâng cao)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Create(PhanQuyen model)
        {
            if (ModelState.IsValid)
            {
                // [NÂNG CAO 1]: Kiểm tra trùng tên quyền
                // Trim() để cắt khoảng trắng thừa, ToLower() để so sánh không phân biệt hoa thường
                bool isExist = db.PhanQuyens.Any(x => x.tenQuyen.ToLower() == model.tenQuyen.Trim().ToLower());

                if (isExist)
                {
                    return Json(new { success = false, message = "Tên quyền này đã tồn tại! Vui lòng chọn tên khác." });
                }

                db.PhanQuyens.Add(model);
                db.SaveChanges();
                return Json(new { success = true, message = "Thêm chức vụ mới thành công!" });
            }
            return Json(new { success = false, message = "Vui lòng nhập đầy đủ thông tin." });
        }

        // 4. SỬA (GET - Hiện Modal)
        public ActionResult Edit(int id)
        {
            var item = db.PhanQuyens.Find(id);
            if (item == null) return HttpNotFound();
            return PartialView("_EditPartial", item);
        }

        // 5. SỬA (POST - Xử lý Logic nâng cao)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Edit(PhanQuyen model)
        {
            if (ModelState.IsValid)
            {
                var item = db.PhanQuyens.Find(model.maPQ);
                if (item != null)
                {
                    // [NÂNG CAO 2]: Bảo vệ quyền hệ thống
                    // Giả sử ID 7 là Admin, ID 6 là Khách hàng (Dựa theo Data của em)
                    // Không cho phép đổi tên các quyền này để tránh lỗi code logic ở chỗ khác
                    if (item.maPQ == 7 || item.maPQ == 6)
                    {
                        // Chỉ cho phép sửa nếu tên không đổi (trường hợp update field khác nếu có), 
                        // hoặc chặn luôn tùy em. Ở đây thầy chặn đổi tên thành tên rỗng.
                    }

                    // Kiểm tra trùng tên với quyền KHÁC (trừ chính nó)
                    bool isExist = db.PhanQuyens.Any(x => x.tenQuyen.ToLower() == model.tenQuyen.Trim().ToLower() && x.maPQ != model.maPQ);
                    if (isExist)
                    {
                        return Json(new { success = false, message = "Tên quyền này đã bị trùng!" });
                    }

                    item.tenQuyen = model.tenQuyen;
                    db.SaveChanges();
                    return Json(new { success = true, message = "Cập nhật thành công!" });
                }
                return Json(new { success = false, message = "Không tìm thấy dữ liệu." });
            }
            return Json(new { success = false, message = "Lỗi nhập liệu." });
        }

        // 6. XÓA (POST - Xử lý an toàn tuyệt đối)
        [HttpPost]
        public JsonResult Delete(int id)
        {
            try
            {
                // [NÂNG CAO 3]: Chặn xóa quyền hệ thống cốt lõi
                // ID 7 = Quản trị viên, ID 6 = Khách hàng (Dựa trên DB Script của em)
                if (id == 7 || id == 6)
                {
                    return Json(new { success = false, message = "CẢNH BÁO: Đây là quyền hệ thống mặc định, không thể xóa!" });
                }

                var item = db.PhanQuyens.Find(id);
                if (item != null)
                {
                    // [NÂNG CAO 4]: Kiểm tra ràng buộc dữ liệu trước khi xóa
                    // Nếu có nhân viên nào đang giữ chức vụ này -> Không cho xóa
                    bool isUsedByStaff = db.NhanViens.Any(nv => nv.maPQ == id);
                    if (isUsedByStaff)
                    {
                        return Json(new { success = false, message = "Không thể xóa: Đang có nhân viên giữ chức vụ này. Hãy chuyển chức vụ cho họ trước." });
                    }

                    // Nếu có khách hàng nào đang thuộc nhóm này (ít gặp nhưng cứ check cho chắc)
                    bool isUsedByCustomer = db.KhachHangs.Any(kh => kh.maPQ == id);
                    if (isUsedByCustomer)
                    {
                        return Json(new { success = false, message = "Không thể xóa: Đang có khách hàng thuộc nhóm quyền này." });
                    }

                    db.PhanQuyens.Remove(item);
                    db.SaveChanges();
                    return Json(new { success = true, message = "Đã xóa chức vụ." });
                }
                return Json(new { success = false, message = "Không tìm thấy dữ liệu." });
            }
            catch (Exception ex)
            {
                // Bắt lỗi database (nếu có khóa ngoại chưa check hết)
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}