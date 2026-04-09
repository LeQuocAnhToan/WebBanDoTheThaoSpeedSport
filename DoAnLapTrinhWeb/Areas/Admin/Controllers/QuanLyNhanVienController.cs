using DoAnLapTrinhWeb.Filters;
using DoAnLapTrinhWeb.Models;
using PagedList;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Mvc;

namespace DoAnLapTrinhWeb.Areas.Admin.Controllers
{
    // Cấp quyền cho Admin (7) và Quản lý (1) vào Controller này
    [PhanQuyenKiemTra(MaQuyen = new int[] { RoleConst.Admin, RoleConst.QuanLy })]
    public class QuanLyNhanVienController : Controller
    {
        private ShopTheThao_Online1Entities db = new ShopTheThao_Online1Entities();

        // 1. DANH SÁCH NHÂN VIÊN
        public ActionResult Index(int? page)
        {
            ViewBag.Title = "Quản lý Nhân Viên";
            ViewBag.Menu = "Employee";

            int pageSize = 10;
            int pageNumber = (page ?? 1);

            var list = db.NhanViens
                         .Include(n => n.PhanQuyen)
                         .OrderBy(n => n.maNV)
                         .ToPagedList(pageNumber, pageSize);

            return View(list);
        }


        // 2. TẠO MỚI (GET)
        public ActionResult Create()
        {
            // Chặn Quản lý (Role 1) truy cập vào form thêm mới
            if ((int)Session["MaPQ"] != RoleConst.Admin) return RedirectToAction("LoiPhanQuyen", "AdminDashboard");

            ViewBag.maPQ = new SelectList(db.PhanQuyens.Where(p => p.maPQ != 6), "maPQ", "tenQuyen");
            return PartialView("_CreatePartial");
        }

        // 3. TẠO MỚI (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Create(NhanVien model, string MatKhau)
        {
            // Chặn nếu không phải Admin
            if ((int)Session["MaPQ"] != RoleConst.Admin)
                return Json(new { success = false, message = "Bạn không có quyền thực hiện chức năng này!" });

            if (ModelState.IsValid)
            {
                if (db.NhanViens.Any(x => x.tenDangNhap == model.tenDangNhap))
                    return Json(new { success = false, message = "Tên đăng nhập đã tồn tại!" });

                if (db.NhanViens.Any(x => x.email == model.email))
                    return Json(new { success = false, message = "Email đã được sử dụng!" });

                if (!string.IsNullOrEmpty(MatKhau))
                {
                    model.matKhauHash = GetSHA256(MatKhau);
                }
                else
                {
                    return Json(new { success = false, message = "Vui lòng nhập mật khẩu!" });
                }

                model.ngayVaoLam = DateTime.Now;
                model.trangThai = "Hoạt động";

                db.NhanViens.Add(model);
                db.SaveChanges();
                return Json(new { success = true, message = "Thêm nhân viên thành công!" });
            }
            return Json(new { success = false, message = "Vui lòng kiểm tra lại thông tin." });
        }

        // 4. SỬA (GET)
        public ActionResult Edit(int id)
        {
            // Chặn Quản lý
            if ((int)Session["MaPQ"] != RoleConst.Admin) return HttpNotFound();

            var item = db.NhanViens.Find(id);
            if (item == null) return HttpNotFound();

            ViewBag.maPQ = new SelectList(db.PhanQuyens.Where(p => p.maPQ != 6), "maPQ", "tenQuyen", item.maPQ);
            var listStatus = new List<string> { "Hoạt động", "Bị khóa" };
            ViewBag.TrangThaiList = new SelectList(listStatus, item.trangThai);

            return PartialView("_EditPartial", item);
        }

        // 5. SỬA (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Edit(NhanVien model, string MatKhauMoi)
        {
            // Chặn Quản lý
            if ((int)Session["MaPQ"] != RoleConst.Admin)
                return Json(new { success = false, message = "Bạn không có quyền sửa thông tin nhân viên!" });

            if (ModelState.IsValid)
            {
                var nv = db.NhanViens.Find(model.maNV);
                if (nv != null)
                {
                    bool isEmailExist = db.NhanViens.Any(x => x.email == model.email && x.maNV != model.maNV);
                    if (isEmailExist)
                    {
                        return Json(new { success = false, message = "Email này đã được nhân viên khác sử dụng!" });
                    }

                    nv.hoTen = model.hoTen;
                    nv.sdt = model.sdt;
                    nv.email = model.email;
                    nv.diaChi = model.diaChi;
                    nv.maPQ = model.maPQ;
                    nv.luong = model.luong;
                    nv.trangThai = model.trangThai;

                    if (!string.IsNullOrEmpty(MatKhauMoi))
                    {
                        nv.matKhauHash = GetSHA256(MatKhauMoi);
                    }

                    db.SaveChanges();
                    return Json(new { success = true, message = "Cập nhật thông tin thành công!" });
                }
                return Json(new { success = false, message = "Lỗi: Không tìm thấy nhân viên." });
            }

            return Json(new { success = false, message = "Vui lòng kiểm tra lại thông tin nhập vào." });
        }

        // 6. XÓA (POST)
        [HttpPost]
        public JsonResult Delete(int id)
        {
            // Chặn Quản lý
            if ((int)Session["MaPQ"] != RoleConst.Admin)
                return Json(new { success = false, message = "Bạn không được phép xóa nhân viên!" });

            try
            {
                var item = db.NhanViens.Find(id);
                if (item != null)
                {
                    if (Session["UserName"] != null && item.tenDangNhap == Session["UserName"].ToString())
                    {
                        return Json(new { success = false, message = "Không thể xóa tài khoản đang đăng nhập!" });
                    }

                    db.NhanViens.Remove(item);
                    db.SaveChanges();
                    return Json(new { success = true, message = "Đã xóa nhân viên." });
                }
                return Json(new { success = false, message = "Không tìm thấy." });
            }
            catch
            {
                return Json(new { success = false, message = "Không thể xóa (dính khóa ngoại). Hãy khóa tài khoản thay vì xóa." });
            }
        }

        // --- HÀM MÃ HÓA SHA256 ---
        public static string GetSHA256(string text)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(text));
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }
                return builder.ToString();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}