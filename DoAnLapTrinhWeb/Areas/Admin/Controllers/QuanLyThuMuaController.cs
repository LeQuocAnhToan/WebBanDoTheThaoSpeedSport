using DoAnLapTrinhWeb.Filters;
using DoAnLapTrinhWeb.Helpers; // Để dùng MailHelper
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
    [PhanQuyenKiemTra(MaQuyen = new int[] { RoleConst.QuanLy | RoleConst.KyThuat})]
    public class QuanLyThuMuaController : Controller
    {
        private ShopTheThao_Online1Entities db = new ShopTheThao_Online1Entities();

        // 1. DANH SÁCH YÊU CẦU (Index)
        public ActionResult Index(int? page)
        {
            ViewBag.Title = "Quản lý Thu Mua";
            ViewBag.Menu = "Services";

            int pageSize = 10;
            int pageNumber = (page ?? 1);

            var list = db.PhieuThuMuas
                         .Include(p => p.SanPhamSoHuu.KhachHang)
                         .Include(p => p.SanPhamSoHuu.ChiTietSanPham.SanPham)
                         .Include(p => p.NhanVien)
                         // Sắp xếp: Phiếu mới nhất lên đầu (để dễ xử lý)
                         .OrderByDescending(p => p.ngayYeuCau)
                         .ToPagedList(pageNumber, pageSize);

            return View(list);
        }

        // 2. XEM CHI TIẾT (Modal) - Dữ liệu hiển thị
        public ActionResult Details(int id)
        {
            var phieu = db.PhieuThuMuas
                          .Include(p => p.SanPhamSoHuu.KhachHang)
                          .Include(p => p.SanPhamSoHuu.ChiTietSanPham.SanPham)
                          .Include(p => p.SanPhamSoHuu.ChiTietSanPham)
                          .FirstOrDefault(p => p.maPTM == id);

            if (phieu == null) return HttpNotFound();

            return PartialView("_DetailsPartial", phieu);
        }

        // 3. HIỆN FORM ĐỊNH GIÁ (GET)
        public ActionResult Edit(int id)
        {
            var phieu = db.PhieuThuMuas.Find(id);
            if (phieu == null) return HttpNotFound();

            // Danh sách các bước trong quy trình Thu Cũ Đổi Mới
            var listStatus = new List<string> { "Chờ định giá", "Đã định giá", "Khách đồng ý", "Hoàn tất", "Từ chối" };
            ViewBag.TrangThaiList = new SelectList(listStatus, phieu.trangThai);

            return PartialView("_EditPartial", phieu);
        }

        // 4. XỬ LÝ ĐỊNH GIÁ & GỬI MAIL (POST - AJAX)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Edit(PhieuThuMua model, string GhiChuAdmin)
        {
            try
            {
                var phieu = db.PhieuThuMuas
                              .Include(p => p.SanPhamSoHuu.KhachHang)
                              .Include(p => p.SanPhamSoHuu.ChiTietSanPham.SanPham)
                              .FirstOrDefault(p => p.maPTM == model.maPTM);

                if (phieu != null)
                {
                    // A. Cập nhật dữ liệu vào Database
                    phieu.trangThai = model.trangThai;
                    phieu.giaDinhGiaCuaShop = model.giaDinhGiaCuaShop; // Giá Shop chốt

                    // Gán nhân viên xử lý
                    if (Session["MaNhanVien"] != null)
                    {
                        phieu.maNV = (int)Session["MaNhanVien"];
                    }

                    // (Nếu em muốn lưu GhiChuAdmin vào DB thì thêm code ở đây, cần tạo cột mới trong DB trước)
                    // phieu.ghiChu = GhiChuAdmin; 

                    db.SaveChanges(); // Lưu xong mới gửi mail

                    // B. LOGIC GỬI EMAIL CHUYÊN NGHIỆP CHO KHÁCH
                    var khachHang = phieu.SanPhamSoHuu.KhachHang;
                    var tenSP = phieu.SanPhamSoHuu.ChiTietSanPham.SanPham.tenSP;

                    if (khachHang != null && !string.IsNullOrEmpty(khachHang.email))
                    {
                        string subject = "";
                        string body = "";
                        string giaShop = (phieu.giaDinhGiaCuaShop ?? 0).ToString("N0") + " VNĐ";
                        string ghiChuText = string.IsNullOrEmpty(GhiChuAdmin) ? "Không có" : GhiChuAdmin;

                        // Kịch bản 1: ĐÃ ĐỊNH GIÁ (Gửi báo giá sơ bộ -> Mời ra Shop)
                        if (model.trangThai == "Đã định giá")
                        {
                            subject = $"[SpeedSport] Báo giá thu mua đơn #{phieu.maPTM}";
                            body = $@"
                                <h3>Chào {khachHang.hoTen},</h3>
                                <p>Shop đã nhận được yêu cầu thu mua sản phẩm: <b>{tenSP}</b>.</p>
                                <p>Dựa trên hình ảnh bạn cung cấp, Shop xin đưa ra mức định giá <b>ƯỚC TÍNH</b> là:</p>
                                <h2 style='color:#e74a3b'>{giaShop}</h2>
                                <p><i>Ghi chú từ nhân viên: {ghiChuText}</i></p>
                                <hr/>
                                <p><b>⚠️ HƯỚNG DẪN TIẾP THEO:</b></p>
                                <ul>
                                    <li>Mang sản phẩm đến cửa hàng tại: <b>123 Đường Thể Thao, TP.HCM</b></li>
                                    <li>Gặp nhân viên kỹ thuật để kiểm tra thực tế.</li>
                                </ul>
                                <p>Nếu sản phẩm đúng như ảnh, chúng tôi sẽ thanh toán ngay lập tức.</p>";
                        }
                        // Kịch bản 2: HOÀN TẤT (Đã kiểm tra tại shop xong, trả tiền)
                        else if (model.trangThai == "Hoàn tất")
                        {
                            subject = $"[SpeedSport] Thu mua thành công đơn #{phieu.maPTM}";
                            body = $@"
                                <h3>Giao dịch thành công!</h3>
                                <p>Sản phẩm <b>{tenSP}</b> đã vượt qua kiểm định.</p>
                                <p>Số tiền <b>{giaShop}</b> đã được thanh toán cho bạn.</p>
                                <p>Cảm ơn bạn đã tin tưởng dịch vụ Trade-in của chúng tôi.</p>";
                        }
                        // Kịch bản 3: TỪ CHỐI
                        else if (model.trangThai == "Từ chối")
                        {
                            subject = $"[SpeedSport] Thông báo về đơn thu mua #{phieu.maPTM}";
                            body = $@"
                                <p>Chào bạn,</p>
                                <p>Rất tiếc, chúng tôi không thể thu mua sản phẩm <b>{tenSP}</b>.</p>
                                <p><b>Lý do:</b> {ghiChuText}</p>
                                <p>Hẹn gặp lại bạn ở các giao dịch sau.</p>";
                        }

                        // Gửi mail đi (Bọc try-catch riêng để mail lỗi không làm crash web)
                        if (!string.IsNullOrEmpty(body))
                        {
                            try
                            {
                                new MailHelper().SendMail(khachHang.email, subject, body);
                            }
                            catch { /* Ghi log lỗi mail */ }
                        }
                    }

                    return Json(new { success = true, message = "Đã cập nhật và gửi Email thông báo cho khách!" });
                }
                return Json(new { success = false, message = "Lỗi: Không tìm thấy phiếu." });
            }
            catch (Exception ex)
            {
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