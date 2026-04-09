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
    [PhanQuyenKiemTra(MaQuyen = new int[] { RoleConst.Admin, RoleConst.QuanLy, RoleConst.BanHang, RoleConst.KyThuat })]
    public class QuanLyKhoController : Controller
    {
        private ShopTheThao_Online1Entities db = new ShopTheThao_Online1Entities();

        // 1. DANH SÁCH TỒN KHO (Chi tiết theo Size/Màu)
        public ActionResult Index(int? page, string searchString)
        {
            ViewBag.Title = "Quản lý Tồn Kho";
            ViewBag.Menu = "Inventory"; // Active menu Kho

            int pageSize = 15; // Hiển thị nhiều hơn chút để dễ nhìn bao quát
            int pageNumber = (page ?? 1);

            // Lấy bảng ChiTietSanPham + tên SP cha
            var query = db.ChiTietSanPhams.Include(c => c.SanPham);

            // Tìm kiếm (nếu có)
            if (!string.IsNullOrEmpty(searchString))
            {
                query = query.Where(c => c.SanPham.tenSP.Contains(searchString) || c.maCTSP.ToString() == searchString);
            }

            // QUAN TRỌNG: Sắp xếp số lượng TĂNG DẦN (Cái nào sắp hết thì hiện lên đầu để nhập hàng)
            var list = query.OrderBy(c => c.soLuongTon).ToPagedList(pageNumber, pageSize);

            return View(list);
        }

        // 2. NHẬP HÀNG (GET - Hiện Modal)
        public ActionResult Import(int id)
        {
            var item = db.ChiTietSanPhams.Include(c => c.SanPham).FirstOrDefault(c => c.maCTSP == id);
            if (item == null) return HttpNotFound();
            return PartialView("_ImportPartial", item);
        }

        // 3. NHẬP HÀNG (POST - Xử lý cộng dồn)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Import(int maCTSP, int soLuongNhap, string ghiChu)
        {
            try
            {
                var item = db.ChiTietSanPhams.Find(maCTSP);
                if (item != null)
                {
                    if (soLuongNhap <= 0)
                        return Json(new { success = false, message = "Số lượng nhập phải lớn hơn 0!" });

                    // Cộng dồn số lượng
                    item.soLuongTon = item.soLuongTon + soLuongNhap;


                    db.SaveChanges();
                    return Json(new { success = true, message = $"Đã nhập thêm {soLuongNhap} sản phẩm. Tồn kho mới: {item.soLuongTon}" });
                }
                return Json(new { success = false, message = "Không tìm thấy sản phẩm." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }
    }
}