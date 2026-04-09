using DoAnLapTrinhWeb.Helpers;
using DoAnLapTrinhWeb.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace DoAnLapTrinhWeb.Controllers
{
    public class DoAn_UserController : Controller
    {
        private ShopTheThao_Online1Entities db = new ShopTheThao_Online1Entities();

        // =============================================
        // 1. ĐĂNG KÝ
        // =============================================
        [AllowAnonymous]
        public ActionResult DangKy()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public ActionResult DangKy(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                // 1. Kiểm tra trùng lặp
                var khachDaTonTai = db.KhachHangs.FirstOrDefault(k => k.tenDangNhap == model.TenDangNhap || k.email == model.Email);
                var nvDaTonTai = db.NhanViens.FirstOrDefault(n => n.tenDangNhap == model.TenDangNhap || n.email == model.Email);

                if (khachDaTonTai != null || nvDaTonTai != null)
                {
                    ModelState.AddModelError("", "Tên đăng nhập hoặc Email này đã được sử dụng.");
                    return View(model);
                }

                // 2. Tạo khách hàng mới
                KhachHang newCustomer = new KhachHang
                {
                    hoTen = model.HoTen,
                    sdt = model.SoDienThoai,
                    email = model.Email,
                    diaChi = model.DiaChi,
                    tenDangNhap = model.TenDangNhap,
                    matKhauHash = PasswordHelper.HashPassword(model.MatKhau),
                    maPQ = 6,
                    trangThai = "Hoạt động",
                    diemTichLuy = 0,
                    ngaySinh = null
                };

                // 3. Lưu vào CSDL
                db.KhachHangs.Add(newCustomer);
                db.SaveChanges();

                // 4. Gửi Email Chào mừng
                try
                {
                    string subject = "Chào mừng bạn đến với SpeedSport!";
                    string content = $@"
                        <div style='font-family: Arial, sans-serif; padding: 20px; border: 1px solid #ddd;'>
                            <h2 style='color: #007bff;'>Đăng ký tài khoản thành công!</h2>
                            <p>Xin chào <b>{model.HoTen}</b>,</p>
                            <p>Cảm ơn bạn đã tin tưởng và trở thành thành viên của SpeedSport.</p>
                            <p>Thông tin đăng nhập của bạn:</p>
                            <ul>
                                <li><b>Tên đăng nhập:</b> {model.TenDangNhap}</li>
                                <li><b>Email:</b> {model.Email}</li>
                            </ul>
                            <p>Hãy đăng nhập ngay để khám phá những sản phẩm thể thao chất lượng nhé!</p>
                            <br>
                            <p>Trân trọng,<br><b>Đội ngũ SpeedSport</b></p>
                        </div>";

                    new MailHelper().SendMail(model.Email, subject, content);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("Gửi mail thất bại: " + ex.Message);
                }

                TempData["SuccessMessage"] = "Đăng ký thành công! Email xác nhận đã được gửi đến bạn.";
                return RedirectToAction("DangNhap");
            }

            return View(model);
        }

        // =============================================
        // 2. ĐĂNG NHẬP
        // =============================================
        [AllowAnonymous]
        public ActionResult DangNhap(string returnUrl)
        {
            var model = new LoginViewModel();
            if (Request.Cookies["RememberUserEmail"] != null)
            {
                model.TenDangNhap = Request.Cookies["RememberUserEmail"].Value;
                model.GhiNho = true;
            }
            ViewBag.ReturnUrl = returnUrl;
            return View(model);
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public ActionResult DangNhap(LoginViewModel model, string returnUrl)
        {
            if (!ModelState.IsValid) return View(model);

            // A. Kiểm tra Nhân Viên (Admin)
            var nhanVien = db.NhanViens.Include(n => n.PhanQuyen)
                .FirstOrDefault(n => n.tenDangNhap == model.TenDangNhap || n.email == model.TenDangNhap);

            if (nhanVien != null)
            {
                if (PasswordHelper.VerifyPassword(model.MatKhau, nhanVien.matKhauHash))
                {
                    Session["UserID"] = nhanVien.maNV;
                    Session["UserName"] = nhanVien.hoTen;
                    Session["UserRole"] = nhanVien.PhanQuyen.tenQuyen;
                    Session["UserMaPQ"] = nhanVien.maPQ;

                    HandleRememberMeCookie(model.TenDangNhap, model.GhiNho);
                    return RedirectToAction("Index", "AdminDashboard", new { Area = "Admin" });
                }
            }

            // B. Kiểm tra Khách Hàng
            var khachHang = db.KhachHangs.Include(k => k.PhanQuyen)
                .FirstOrDefault(k => k.tenDangNhap == model.TenDangNhap || k.email == model.TenDangNhap);

            if (khachHang != null)
            {
                if (PasswordHelper.VerifyPassword(model.MatKhau, khachHang.matKhauHash))
                {
                    // 1. Lưu Session
                    Session["UserID"] = khachHang.maKH;
                    Session["MaKhachHang"] = khachHang.maKH;
                    Session["UserName"] = khachHang.hoTen;
                    Session["UserEmail"] = khachHang.email;
                    Session["UserRole"] = khachHang.PhanQuyen.tenQuyen;
                    Session["UserMaPQ"] = khachHang.maPQ;

                    // 2. LẤY GIỎ HÀNG TỪ CSDL LÊN SESSION (Code thầy sửa ở đây)
                    // Em phải dùng biến 'khachHang' (chữ thường) chứ không phải Class 'KhachHang'
                    LayGioHangTuCSDL(khachHang.maKH);

                    // 3. Xử lý Cookie và Chuyển hướng
                    HandleRememberMeCookie(model.TenDangNhap, model.GhiNho);
                    return RedirectToLocal(returnUrl);
                }
            }

            ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng.");
            return View(model);
        }

        // =============================================
        // 3. ĐĂNG XUẤT
        // =============================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DangXuat()
        {
            Session.Clear();
            Session.Abandon();
            return RedirectToAction("Index", "DoAn_Shop");
        }

        // =============================================
        // 4. QUÊN MẬT KHẨU
        // =============================================
        [AllowAnonymous]
        public ActionResult QuenMatKhau()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public ActionResult QuenMatKhau(ForgotPasswordViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = db.KhachHangs.FirstOrDefault(k => k.email == model.Email);
                if (user != null)
                {
                    Session["ResetPasswordMaKH"] = user.maKH;
                    return RedirectToAction("DatLaiMatKhau");
                }
                ModelState.AddModelError("", "Không tìm thấy tài khoản với Email này.");
            }
            return View(model);
        }

        [AllowAnonymous]
        public ActionResult DatLaiMatKhau()
        {
            if (Session["ResetPasswordMaKH"] == null)
            {
                TempData["ErrorMessage"] = "Vui lòng xác thực email của bạn trước.";
                return RedirectToAction("QuenMatKhau");
            }
            return View(new ResetPasswordViewModel());
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public ActionResult DatLaiMatKhau(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            if (Session["ResetPasswordMaKH"] == null)
            {
                TempData["ErrorMessage"] = "Phiên làm việc đã hết hạn. Vui lòng thử lại.";
                return RedirectToAction("QuenMatKhau");
            }

            try
            {
                int maKH = (int)Session["ResetPasswordMaKH"];
                var user = db.KhachHangs.Find(maKH);

                if (user == null)
                {
                    ModelState.AddModelError("", "Lỗi: Không tìm thấy người dùng.");
                    return View(model);
                }

                user.matKhauHash = PasswordHelper.HashPassword(model.MatKhauMoi);
                db.Entry(user).State = EntityState.Modified;
                db.SaveChanges();

                Session.Remove("ResetPasswordMaKH");
                TempData["SuccessMessage"] = "Đổi mật khẩu thành công! Vui lòng đăng nhập lại.";
                return RedirectToAction("DangNhap");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Đã xảy ra lỗi. Vui lòng thử lại. " + ex.Message);
                return View(model);
            }
        }

        // =============================================
        // 5. CÁC HÀM HỖ TRỢ (PRIVATE)
        // =============================================
        private void HandleRememberMeCookie(string tenDangNhap, bool rememberMe)
        {
            if (rememberMe)
            {
                HttpCookie emailCookie = new HttpCookie("RememberUserEmail");
                emailCookie.Value = tenDangNhap;
                emailCookie.Expires = DateTime.Now.AddDays(30);
                Response.Cookies.Add(emailCookie);
            }
            else
            {
                if (Request.Cookies["RememberUserEmail"] != null)
                {
                    var c = new HttpCookie("RememberUserEmail") { Expires = DateTime.Now.AddDays(-1) };
                    Response.Cookies.Add(c);
                }
            }
        }

        // Hàm hỗ trợ: Lấy giỏ hàng từ DB đẩy vào Session khi đăng nhập
        private void LayGioHangTuCSDL(int maKH)
        {
            // 1. Tìm giỏ hàng trong DB
            var gioHangDB = db.GioHangs.FirstOrDefault(g => g.maKH == maKH);
            if (gioHangDB != null)
            {
                // 2. Lấy chi tiết giỏ hàng
                var chiTietDB = db.ChiTietGioHangs.Where(c => c.maGH == gioHangDB.maGH).ToList();

                // 3. Tạo List cho Session
                List<GioHangItem> lstGioHangSession = new List<GioHangItem>();

                foreach (var itemDB in chiTietDB)
                {
                    var ctsp = db.ChiTietSanPhams.Find(itemDB.maCTSP);
                    if (ctsp != null) // Kiểm tra null để tránh lỗi
                    {
                        var sp = db.SanPhams.Find(ctsp.maSP);
                        if (sp != null)
                        {
                            GioHangItem item = new GioHangItem();
                            item.MaChiTietSP = itemDB.maCTSP;
                            item.MaSanPham = sp.maSP;
                            item.TenSanPham = sp.tenSP;
                            item.HinhAnh = ctsp.hinhAnhCT;
                            item.Size = ctsp.kichCo;
                            item.MauSac = ctsp.mauSac;
                            item.DonGia = (decimal)ctsp.giaBan;
                            item.SoLuong = itemDB.soLuong;

                            lstGioHangSession.Add(item);
                        }
                    }
                }

                // 4. Cập nhật vào Session
                Session["GioHang"] = lstGioHangSession;
            }
        }
        // Thêm/Sửa hàm này ở cuối file DoAn_UserController.cs
        private void LayYeuThichTuCSDL(int maKH)
        {
            // 1. Lấy từ DB
            var listDB = db.YeuThiches.Where(y => y.maKH == maKH).ToList();

            if (listDB.Any())
            {
                List<YeuThichViewModel> lstSession = new List<YeuThichViewModel>();

                foreach (var yt in listDB)
                {
                    var ctsp = db.ChiTietSanPhams.Find(yt.maCTSP);
                    if (ctsp != null)
                    {
                        var sp = db.SanPhams.Find(ctsp.maSP);
                        if (sp != null)
                        {
                            // Chuyển đổi sang ViewModel
                            YeuThichViewModel item = new YeuThichViewModel
                            {
                                MaChiTietSP = ctsp.maCTSP,
                                MaSanPham = sp.maSP,
                                TenSanPham = sp.tenSP,
                                HinhAnh = ctsp.hinhAnhCT,
                                DonGia = ctsp.giaBan,
                                Size = ctsp.kichCo,
                                MauSac = ctsp.mauSac
                            };
                            lstSession.Add(item);
                        }
                    }
                }
                // 2. Đẩy vào Session
                Session["YeuThich"] = lstSession;
            }
        }
        private ActionResult RedirectToLocal(string returnUrl)
        {
            if (Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
            return RedirectToAction("Index", "DoAn_Shop");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}