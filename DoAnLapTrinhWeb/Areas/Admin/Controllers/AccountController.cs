using DoAnLapTrinhWeb.Models;
using DoAnLapTrinhWeb.Areas.Admin.Models;
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web.Mvc;
using System.Web.Security;

namespace DoAnLapTrinhWeb.Areas.Admin.Controllers
{
    public class AccountController : Controller
    {
        
        private ShopTheThao_Online1Entities db = new ShopTheThao_Online1Entities();

        // GET: Admin/Account/Login
        [AllowAnonymous]
        public ActionResult Login(string returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public ActionResult Login(DoAnLapTrinhWeb.Areas.Admin.Models.LoginViewModel model, string returnUrl)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // 1. Kiểm tra user từ CSDL
            var user = KiemTraNguoiDung(model.Username, model.Password);

            if (user != null)
            {
                // 2. Kiểm tra tài khoản có bị khóa không
                if (user.trangThai != "Hoạt động")
                {
                    ModelState.AddModelError("", "Tài khoản của bạn đang bị khóa.");
                    return View(model);
                }

                // 3. Tạo vé đăng nhập (Cookie)
                FormsAuthentication.SetAuthCookie(model.Username, model.RememberMe);

                // 4. LƯU SESSION QUAN TRỌNG (Sửa đoạn này)
                Session["UserHoTen"] = user.hoTen;
                Session["UserHinhAnh"] = user.hinhAnh;
                Session["MaNhanVien"] = user.maNV; // Lưu mã để gán vào đơn hàng/phiếu thu mua

                // --- QUAN TRỌNG NHẤT: Lưu Mã Quyền để bộ lọc Filter hoạt động ---
                Session["MaPQ"] = user.maPQ;

                // Lưu tên quyền để hiển thị đẹp (nếu cần)
                if (user.PhanQuyen != null)
                {
                    Session["UserTenQuyen"] = user.PhanQuyen.tenQuyen;
                }

                // 5. Chuyển hướng
                if (Url.IsLocalUrl(returnUrl) && returnUrl.Length > 1 && returnUrl.StartsWith("/")
                    && !returnUrl.StartsWith("//") && !returnUrl.StartsWith("/\\"))
                {
                    return Redirect(returnUrl);
                }
                else
                {
                    // Sửa "Home" thành "AdminDashboard" cho khớp với tên Controller của em
                    return RedirectToAction("Index", "AdminDashboard", new { Area = "Admin" }); // Sửa lại tên controller đích cho đúng
                }
            }
            else
            {
                ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng.");
                return View(model);
            }
        }

        // Hàm kiểm tra user (Giữ nguyên)
        private NhanVien KiemTraNguoiDung(string username, string password)
        {
            string matKhauDaBam = HashPassword(password);
            return db.NhanViens.FirstOrDefault(
                n => n.tenDangNhap == username
                && n.matKhauHash == matKhauDaBam
            );
        }

        // Hàm Băm SHA-256 (Giữ nguyên)
        private string HashPassword(string password)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }
                return builder.ToString();
            }
        }

        // Logout (Giữ nguyên)
        public ActionResult Logout()
        {
            FormsAuthentication.SignOut();
            Session.Clear();
            Session.Abandon();
            return RedirectToAction("Login", "Account");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}