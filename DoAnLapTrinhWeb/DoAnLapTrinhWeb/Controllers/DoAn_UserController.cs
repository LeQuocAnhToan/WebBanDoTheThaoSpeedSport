using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using DoAnLapTrinhWeb.Models; // Sử dụng các model của em (DbContext, TAIKHOAN, KHACHHANG)
using DoAnLapTrinhWeb.Helpers; // Sử dụng lớp mã hóa

namespace DoAnLapTrinhWeb.Controllers
{
    public class DoAn_UserController : Controller
    {
        Shopthethao_OnlineEntities db = new Shopthethao_OnlineEntities();
        // GET: DoAn_User
        public ActionResult Register()
        {
            return View();
        }

        // POST: /DoAn_User/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                // 1. Kiểm tra xem Email đã tồn tại chưa
                var existingAccount = db.TAIKHOANs.FirstOrDefault(t => t.Email == model.Email);
                if (existingAccount != null)
                {
                    ModelState.AddModelError("", "Email này đã được sử dụng.");
                    return View(model);
                }

                // 2. Tạo mới tài khoản
                var newAccount = new TAIKHOAN
                {
                    Email = model.Email,
                    MatKhau = MaHoa.ToSHA256(model.MatKhau), // Mã hóa mật khẩu
                    LoaiTaiKhoan = "KhachHang",
                    //TrangThai = true
                };
                db.TAIKHOANs.Add(newAccount);
                db.SaveChanges(); // Lưu để lấy được MaTaiKhoan tự tăng

                // 3. Tạo mới khách hàng liên kết với tài khoản
                var newCustomer = new KHACHHANG
                {
                    HoTen = model.HoTen,
                    SoDienThoai = model.SoDienThoai,
                    DiaChi = model.DiaChi,
                    MaTaiKhoan = newAccount.MaTaiKhoan // Liên kết khóa ngoại
                };
                db.KHACHHANGs.Add(newCustomer);
                db.SaveChanges();

                // Chuyển hướng đến trang đăng nhập
                return RedirectToAction("Login");
            }

            // Nếu model không hợp lệ, hiển thị lại form với lỗi
            return View(model);
        }

        // GET: /DoAn_User/Login
        public ActionResult DangNhap()
        {
            return View();
        }

        // POST: /DoAn_User/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DangNhap(LoginViewModel model)
        {
            if (ModelState.IsValid)
            {
                var f_password = MaHoa.ToSHA256(model.MatKhau);
                var account = db.TAIKHOANs.FirstOrDefault(t => t.Email == model.Email && t.MatKhau == f_password);

                if (account != null)
                {
                    // Đăng nhập thành công, lưu thông tin vào Session
                    Session["TaiKhoan"] = account;

                    // KIỂM TRA "GHI NHỚ TÀI KHOẢN"
                    if (model.GhiNho)
                    {
                        // Tạo cookie
                        HttpCookie userCookie = new HttpCookie("UserCookie");
                        userCookie["Email"] = model.Email;
                        // Trong thực tế, không nên lưu mật khẩu vào cookie.
                        // Thay vào đó hãy tạo một token duy nhất và lưu vào DB.
                        // Ở đây thầy làm đơn giản để em hiểu cơ chế.
                        userCookie["Password"] = model.MatKhau;
                        userCookie.Expires = DateTime.Now.AddDays(30); // Thời gian sống của cookie
                        Response.Cookies.Add(userCookie);
                    }

                    return RedirectToAction("Index", "DoAn_Shop"); // Chuyển về trang chủ
                }
                else
                {
                    ModelState.AddModelError("", "Email hoặc mật khẩu không chính xác.");
                }
            }
            return View(model);
        }

        // GET: /DoAn_User/Logout
        public ActionResult DangXuat()
        {
            // Xóa Session
            Session.Clear();

            // Xóa cookie bằng cách cho nó hết hạn
            if (Request.Cookies["UserCookie"] != null)
            {
                var c = new HttpCookie("UserCookie");
                c.Expires = DateTime.Now.AddDays(-1);
                Response.Cookies.Add(c);
            }

            return RedirectToAction("Index", "DoAn_Shop");
        }
    }
}
