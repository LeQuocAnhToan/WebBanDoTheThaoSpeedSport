using DoAnLapTrinhWeb.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Data.Entity;
using DoAnLapTrinhWeb.Helpers;
using System.Net;
using System.Net.Mail;

namespace DoAnLapTrinhWeb.Controllers
{
    public class GioHangController : Controller
    {
        private ShopTheThao_Online1Entities db = new ShopTheThao_Online1Entities();

        // 1. LẤY GIỎ HÀNG TỪ SESSION
        private List<GioHangItem> LayGioHang()
        {
            List<GioHangItem> lstGioHang = Session["GioHang"] as List<GioHangItem>;
            if (lstGioHang == null)
            {
                lstGioHang = new List<GioHangItem>();
                Session["GioHang"] = lstGioHang;
            }
            return lstGioHang;
        }

        // 2. THÊM VÀO GIỎ
        [HttpPost]
        public ActionResult ThemVaoGio(int iMaChiTietSP, int iSoLuong)
        {
            List<GioHangItem> lstGioHang = LayGioHang();
            GioHangItem spDaCo = lstGioHang.FirstOrDefault(s => s.MaChiTietSP == iMaChiTietSP);

            if (spDaCo == null)
            {
                ChiTietSanPham ctspFromDB = db.ChiTietSanPhams.SingleOrDefault(s => s.maCTSP == iMaChiTietSP);
                if (ctspFromDB == null) return HttpNotFound();

                SanPham spFromDB = db.SanPhams.SingleOrDefault(s => s.maSP == ctspFromDB.maSP);

                GioHangItem itemMoi = new GioHangItem();
                itemMoi.MaChiTietSP = iMaChiTietSP;
                itemMoi.MaSanPham = spFromDB.maSP;
                itemMoi.TenSanPham = spFromDB.tenSP;
                itemMoi.HinhAnh = ctspFromDB.hinhAnhCT;
                itemMoi.Size = ctspFromDB.kichCo;
                itemMoi.MauSac = ctspFromDB.mauSac;
                itemMoi.SoLuong = iSoLuong;
                itemMoi.DonGia = (decimal)ctspFromDB.giaBan;

                lstGioHang.Add(itemMoi);
            }
            else
            {
                spDaCo.SoLuong += iSoLuong;
            }

            // Nếu muốn lưu giỏ hàng vào CSDL cho user đã đăng nhập thì gọi hàm đó ở đây (Tùy chọn)

            return RedirectToAction("Index", "GioHang");
        }

        // 3. XÓA KHỎI GIỎ
        public ActionResult XoaKhoiGio(int id)
        {
            List<GioHangItem> lstGioHang = LayGioHang();
            GioHangItem spCanXoa = lstGioHang.FirstOrDefault(s => s.MaChiTietSP == id);
            if (spCanXoa != null) lstGioHang.Remove(spCanXoa);
            return RedirectToAction("Index");
        }

        // 4. CẬP NHẬT GIỎ HÀNG
        [HttpPost]
        public ActionResult CapNhatGioHang(int iMaChiTietSP, int iSoLuongMoi)
        {
            List<GioHangItem> lstGioHang = LayGioHang();
            GioHangItem spCanCapNhat = lstGioHang.FirstOrDefault(s => s.MaChiTietSP == iMaChiTietSP);

            if (spCanCapNhat != null)
            {
                if (iSoLuongMoi > 0) spCanCapNhat.SoLuong = iSoLuongMoi;
                else lstGioHang.Remove(spCanCapNhat);
            }
            return RedirectToAction("Index");
        }

        // 5. XEM GIỎ HÀNG
        public ActionResult Index()
        {
            List<GioHangItem> lstGioHang = LayGioHang();

            // Tính toán cơ bản
            if (lstGioHang.Count > 0)
            {
                ViewBag.TongSoLuong = lstGioHang.Sum(item => item.SoLuong);
                ViewBag.TongThanhTien = lstGioHang.Sum(item => item.ThanhTien);
                ViewBag.TongPhaiTra = lstGioHang.Sum(item => item.ThanhTien); // Không còn trừ tiền tín dụng
            }
            else
            {
                ViewBag.TongSoLuong = 0;
                ViewBag.TongThanhTien = 0;
                ViewBag.TongPhaiTra = 0;
            }

            return View(lstGioHang);
        }

        // 6. TRANG THANH TOÁN (GET)
        public ActionResult ThanhToan()
        {
            List<GioHangItem> lstGioHang = LayGioHang();
            if (lstGioHang.Count == 0) return RedirectToAction("Index", "GioHang");
            if (Session["MaKhachHang"] == null)
                return RedirectToAction("DangNhap", "DoAn_User", new { ReturnUrl = Url.Action("ThanhToan", "GioHang") });

            decimal tongThanhTien = lstGioHang.Sum(item => item.ThanhTien);

            // Lấy thông tin khách hàng
            int maKH = (int)Session["MaKhachHang"];
            var khachhang = db.KhachHangs.Find(maKH);

            ThanhToanViewModel viewModel = new ThanhToanViewModel();
            viewModel.HoTen = khachhang.hoTen;
            viewModel.SoDienThoai = khachhang.sdt;
            viewModel.DiaChi = khachhang.diaChi;
            viewModel.CartItems = lstGioHang;
            viewModel.TongTienHang = tongThanhTien;

            // Không còn Tín dụng
            viewModel.TienTinDung = 0;
            viewModel.TongPhaiTra = tongThanhTien;

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThanhToan(ThanhToanViewModel model)
        {
            try
            {
                // A. KIỂM TRA
                int maKH = (int)Session["MaKhachHang"];
                List<GioHangItem> lstGioHang = LayGioHang();
                if (lstGioHang.Count == 0 || Session["MaKhachHang"] == null)
                {
                    return Json(new { success = false, message = "Giỏ hàng trống hoặc phiên đăng nhập hết hạn." });
                }

                if (!ModelState.IsValid)
                {
                    return Json(new { success = false, message = "Vui lòng kiểm tra lại thông tin nhập vào." });
                }

                // B. TÍNH TIỀN (Chỉ tính tổng tiền hàng)
                decimal tongPhaiTra = lstGioHang.Sum(item => item.ThanhTien);

                // C. LƯU VÀO CSDL
                using (var transaction = db.Database.BeginTransaction())
                {
                    try
                    {
                        // 1. Lưu Đơn Hàng
                        DonHang donHangMoi = new DonHang();
                        donHangMoi.maKH = maKH;
                        donHangMoi.ngayDat = DateTime.Now;
                        donHangMoi.tongTien = tongPhaiTra;
                        donHangMoi.diaChiNhanHang = model.DiaChi;
                        donHangMoi.sdtNhanHang = model.SoDienThoai;
                        donHangMoi.trangThai = "Chờ xác nhận";

                        db.DonHangs.Add(donHangMoi);
                        db.SaveChanges(); // Để lấy maDH

                        // 2. Lưu Chi Tiết Đơn Hàng & Trừ Kho
                        foreach (var item in lstGioHang)
                        {
                            ChiTietDonHang chiTiet = new ChiTietDonHang();
                            chiTiet.maDH = donHangMoi.maDH;
                            chiTiet.maCTSP = item.MaChiTietSP;
                            chiTiet.soLuong = item.SoLuong;
                            chiTiet.donGiaTaiThoiDiemMua = item.DonGia;
                            db.ChiTietDonHangs.Add(chiTiet);

                            // Trừ tồn kho
                            var sanPhamTrongKho = db.ChiTietSanPhams.Find(item.MaChiTietSP);
                            if (sanPhamTrongKho != null && sanPhamTrongKho.soLuongTon >= item.SoLuong)
                            {
                                sanPhamTrongKho.soLuongTon -= item.SoLuong;
                            }
                            else
                            {
                                throw new Exception("Sản phẩm " + item.TenSanPham + " không đủ số lượng tồn.");
                            }
                        }

                        // 3. Lưu Thông Tin Thanh Toán
                        ThanhToan tt = new ThanhToan();
                        tt.maDH = donHangMoi.maDH;
                        tt.phuongThuc = model.PhuongThucThanhToan;
                        tt.soTien = tongPhaiTra;
                        tt.trangThai = "ChuaThanhToan";
                        tt.ngayThanhToan = null;
                        db.ThanhToans.Add(tt);

                        db.SaveChanges();
                        transaction.Commit();
                        GuiMailXacNhanDonHang(maKH, donHangMoi, lstGioHang, model.PhuongThucThanhToan);
                        // 1. VNPay
                        if (model.PhuongThucThanhToan == "VnPay")
                        {
                            string vnpayUrl = UrlPayment(0, donHangMoi.maDH.ToString());
                            return Json(new { success = true, type = "vnpay", url = vnpayUrl });
                        }

                        // 2. Chuyển khoản Ngân hàng (VietQR)
                        if (model.PhuongThucThanhToan == "ChuyenKhoan")
                        {
                            string nganHang = "MB";
                            string soTaiKhoan = "0865791728";
                            string chuTaiKhoan = "THAN TRUNG NGHIA";

                            string noiDungCK = "DH" + donHangMoi.maDH;
                            string qrUrl = $"https://img.vietqr.io/image/{nganHang}-{soTaiKhoan}-print.png?amount={tongPhaiTra}&addInfo={noiDungCK}&accountName={chuTaiKhoan}";

                            // Xóa giỏ hàng
                            Session["GioHang"] = null;

                            return Json(new { success = true, type = "banking", qrUrl = qrUrl });
                        }

                        // 3. COD (Thanh toán khi nhận hàng)
                        Session["GioHang"] = null;
                        return Json(new { success = true, type = "cod", message = "Đặt hàng thành công!" });
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        return Json(new { success = false, message = "Lỗi lưu đơn hàng: " + ex.Message });
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }

        public string UrlPayment(int typePayment, string orderCode)
        {
            var lstGioHang = LayGioHang();
            decimal tongPhaiTra = lstGioHang.Sum(item => item.ThanhTien);

            // Cấu hình VNPay (Sandbox)
            string vnp_Returnurl = Url.Action("PaymentConfirm", "GioHang", null, Request.Url.Scheme);
            string vnp_Url = "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html";
            string vnp_TmnCode = "NXK2676S";
            string vnp_HashSecret = "QWYEBCJREGZJSHNROQWREIPHOCWLEKHK";

            VnPayLibrary vnpay = new VnPayLibrary();

            vnpay.AddRequestData("vnp_Version", "2.1.0");
            vnpay.AddRequestData("vnp_Command", "pay");
            vnpay.AddRequestData("vnp_TmnCode", vnp_TmnCode);
            // Số tiền nhân 100 theo quy định VNPay
            vnpay.AddRequestData("vnp_Amount", ((long)tongPhaiTra * 100).ToString());
            vnpay.AddRequestData("vnp_BankCode", "NCB");
            vnpay.AddRequestData("vnp_CreateDate", DateTime.Now.ToString("yyyyMMddHHmmss"));
            vnpay.AddRequestData("vnp_CurrCode", "VND");
            vnpay.AddRequestData("vnp_IpAddr", Utils.GetIpAddress());
            vnpay.AddRequestData("vnp_Locale", "vn");
            vnpay.AddRequestData("vnp_OrderInfo", "Thanh toan don hang:" + orderCode);
            vnpay.AddRequestData("vnp_OrderType", "other");
            vnpay.AddRequestData("vnp_ReturnUrl", vnp_Returnurl);
            vnpay.AddRequestData("vnp_TxnRef", orderCode);

            return vnpay.CreateRequestUrl(vnp_Url, vnp_HashSecret);
        }

        public ActionResult PaymentConfirm()
        {
            if (Request.QueryString.Count > 0)
            {
                string vnp_HashSecret = "QWYEBCJREGZJSHNROQWREIPHOCWLEKHK";
                var vnpayData = Request.QueryString;
                VnPayLibrary vnpay = new VnPayLibrary();

                foreach (string s in vnpayData)
                {
                    if (!string.IsNullOrEmpty(s) && s.StartsWith("vnp_"))
                    {
                        vnpay.AddResponseData(s, vnpayData[s]);
                    }
                }

                long orderId = Convert.ToInt64(vnpay.GetResponseData("vnp_TxnRef"));
                string vnp_ResponseCode = vnpay.GetResponseData("vnp_ResponseCode");
                string vnp_SecureHash = Request.QueryString["vnp_SecureHash"];

                bool checkSignature = vnpay.ValidateSignature(vnp_SecureHash, vnp_HashSecret);

                if (checkSignature)
                {
                    if (vnp_ResponseCode == "00")
                    {
                        // Thanh toán THÀNH CÔNG -> Cập nhật trạng thái
                        var donHang = db.DonHangs.FirstOrDefault(x => x.maDH == orderId);
                        var thanhToan = db.ThanhToans.FirstOrDefault(x => x.maDH == orderId);

                        if (thanhToan != null)
                        {
                            thanhToan.trangThai = "DaThanhToan";
                            thanhToan.ngayThanhToan = DateTime.Now;
                            db.SaveChanges();
                        }

                        // Xóa giỏ hàng
                        Session["GioHang"] = null;

                        TempData["SuccessMessage"] = "Thanh toán VNPay thành công!";
                        return RedirectToAction("DonHangCuaToi", "Account");
                    }
                    else
                    {
                        TempData["ErrorMessage"] = "Giao dịch VNPay thất bại. Mã lỗi: " + vnp_ResponseCode;
                        return RedirectToAction("ThanhToan");
                    }
                }
                else
                {
                    TempData["ErrorMessage"] = "Có lỗi xảy ra trong quá trình xử lý (Sai chữ ký)";
                    return RedirectToAction("ThanhToan");
                }
            }
            return RedirectToAction("Index");
        }

        // 10. MUA NGAY (Mua 1 món)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult MuaNgay(int iMaChiTietSP, int iSoLuong)
        {
            List<GioHangItem> lstGioHang = LayGioHang();
            GioHangItem spDaCo = lstGioHang.FirstOrDefault(s => s.MaChiTietSP == iMaChiTietSP);

            if (spDaCo == null)
            {
                ChiTietSanPham ctspFromDB = db.ChiTietSanPhams.SingleOrDefault(s => s.maCTSP == iMaChiTietSP);
                if (ctspFromDB == null) return HttpNotFound();
                SanPham spFromDB = db.SanPhams.SingleOrDefault(s => s.maSP == ctspFromDB.maSP);

                GioHangItem itemMoi = new GioHangItem();
                itemMoi.MaChiTietSP = iMaChiTietSP;
                itemMoi.MaSanPham = spFromDB.maSP;
                itemMoi.TenSanPham = spFromDB.tenSP;
                itemMoi.HinhAnh = ctspFromDB.hinhAnhCT;
                itemMoi.Size = ctspFromDB.kichCo;
                itemMoi.MauSac = ctspFromDB.mauSac;
                itemMoi.SoLuong = iSoLuong;
                itemMoi.DonGia = (decimal)ctspFromDB.giaBan;
                lstGioHang.Add(itemMoi);
            }
            else
            {
                spDaCo.SoLuong += iSoLuong;
            }
            return RedirectToAction("ThanhToan", "GioHang");
        }

        // GỬI MAIL XÁC NHẬN ĐƠN HÀNG (DÙNG MAILHELPER)
        private void GuiMailXacNhanDonHang(int maKH, DonHang donHang, List<GioHangItem> cartItems, string phuongThucThanhToan)
        {
            // Lấy thông tin khách hàng
            var kh = db.KhachHangs.Find(maKH);
            if (kh == null || string.IsNullOrWhiteSpace(kh.email))
            {
                // Không có email thì không gửi
                return;
            }

            string toEmail = kh.email;
            string subject = $"Xác nhận đơn hàng #{donHang.maDH} - Shop Thể Thao Online";

            // Nội dung mail (HTML)
            string body = $@"
        <h2>Chào {kh.hoTen}, cảm ơn bạn đã đặt hàng tại Shop Speed Sport Online!</h2>
        <p>Đơn hàng của bạn đã được tiếp nhận với thông tin như sau:</p>
        <p><b>Mã đơn hàng:</b> {donHang.maDH}</p>
        <p><b>Ngày đặt:</b> {donHang.ngayDat:dd/MM/yyyy HH:mm}</p>
        <p><b>Địa chỉ nhận hàng:</b> {donHang.diaChiNhanHang}</p>
        <p><b>Số điện thoại nhận hàng:</b> {donHang.sdtNhanHang}</p>
        <p><b>Phương thức thanh toán:</b> {phuongThucThanhToan}</p>
        <br/>
        <table border='1' cellspacing='0' cellpadding='5' style='border-collapse:collapse;'>
            <tr>
                <th>Sản phẩm</th>
                <th>Size</th>
                <th>Màu</th>
                <th>Số lượng</th>
                <th>Đơn giá</th>
                <th>Thành tiền</th>
            </tr>";

            foreach (var item in cartItems)
            {
                body += $@"
            <tr>
                <td>{item.TenSanPham}</td>
                <td>{item.Size}</td>
                <td>{item.MauSac}</td>
                <td>{item.SoLuong}</td>
                <td>{item.DonGia:n0} đ</td>
                <td>{item.ThanhTien:n0} đ</td>
            </tr>";
            }

            body += $@"
        </table>
        <br/>
        <p><b>Tổng tiền:</b> {donHang.tongTien:n0} đ</p>
        <br/>
        <p>Chúng tôi sẽ sớm liên hệ khi đơn hàng được xác nhận và bàn giao cho đơn vị vận chuyển.</p>
        <p>Trân trọng,<br/>Shop Speed Sport Online</p>";

            try
            {
                var mail = new MailHelper();
                mail.SendMail(toEmail, subject, body);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Lỗi gửi mail: " + ex.Message);
            }

        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}