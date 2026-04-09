using DoAnLapTrinhWeb.Models;
using DoAnLapTrinhWeb.Filters;
using PagedList;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace DoAnLapTrinhWeb.Areas.Admin.Controllers
{
    [PhanQuyenKiemTra(MaQuyen = new int[] { RoleConst.Admin, RoleConst.QuanLy, RoleConst.BanHang })]
    public class QuanLyLienHeController : Controller
    {
        private ShopTheThao_Online1Entities db = new ShopTheThao_Online1Entities();

        public ActionResult Index(int? page, string search, string status)
        {
            ViewBag.Title = "Hộp thư liên hệ";
            ViewBag.Menu = "Contact";

            var list = db.LienHes.AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                // Đổi tenNguoiGui -> hoTen
                list = list.Where(l => l.hoTen.Contains(search) || l.email.Contains(search));
                ViewBag.Search = search;
            }

            if (!string.IsNullOrEmpty(status))
            {
                ViewBag.Status = status;
            }

            list = list.OrderByDescending(l => l.ngayGui);

            int pageSize = 10;
            int pageNumber = (page ?? 1);

            return View(list.ToPagedList(pageNumber, pageSize));
        }

        [HttpPost]
        public JsonResult MarkAsRead(int id)
        {
            try
            {
                var item = db.LienHes.Find(id);
                if (item != null)
                {
                    db.SaveChanges();
                    return Json(new { success = true, msg = "Đã đánh dấu đã xử lý." });
                }
                return Json(new { success = false, msg = "Không tìm thấy tin nhắn." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, msg = "Lỗi: " + ex.Message });
            }
        }

        [HttpPost]
        public JsonResult Delete(int id)
        {
            int quyen = int.Parse(Session["MaPQ"].ToString());
            if (quyen == RoleConst.BanHang)
            {
                return Json(new { success = false, msg = "Bạn không có quyền xóa liên hệ!" });
            }

            try
            {
                var item = db.LienHes.Find(id);
                if (item != null)
                {
                    db.LienHes.Remove(item);
                    db.SaveChanges();
                    return Json(new { success = true, msg = "Đã xóa tin nhắn liên hệ." });
                }
                return Json(new { success = false, msg = "Không tìm thấy dữ liệu." });
            }
            catch
            {
                return Json(new { success = false, msg = "Lỗi hệ thống." });
            }
        }
    }
}
