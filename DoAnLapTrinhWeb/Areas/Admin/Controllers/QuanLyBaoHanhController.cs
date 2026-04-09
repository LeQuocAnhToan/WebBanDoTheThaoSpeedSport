using DoAnLapTrinhWeb.Controllers;
using DoAnLapTrinhWeb.Filters;
using DoAnLapTrinhWeb.Helpers; // <--- QUAN TRỌNG: Để gọi class MailHelper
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
    public class QuanLyBaoHanhController : Controller
    {
        private ShopTheThao_Online1Entities db = new ShopTheThao_Online1Entities();

        // 1. DANH SÁCH YÊU CẦU (Index)
        public ActionResult Index(int? page)
        {
            ViewBag.Title = "Quản lý Bảo Hành";
            ViewBag.Menu = "Services";

            int pageSize = 10;
            int pageNumber = (page ?? 1);

            var list = db.PhieuBaoHanhs
                         .Include(p => p.SanPhamSoHuu.KhachHang)
                         .Include(p => p.SanPhamSoHuu.ChiTietSanPham.SanPham)
                         .Include(p => p.NhanVien)
                         // Thầy sửa thành OrderBy (Tăng dần) để ID chạy 1, 2, 3... giống các trang khác
                         .OrderBy(p => p.maPBH)
                         .ToPagedList(pageNumber, pageSize);

            return View(list);
        }

        // 2. XEM CHI TIẾT (Modal)
        public ActionResult Details(int id)
        {
            var phieu = db.PhieuBaoHanhs
                          .Include(p => p.SanPhamSoHuu.KhachHang)
                          .Include(p => p.SanPhamSoHuu.ChiTietSanPham.SanPham)
                          .Include(p => p.SanPhamSoHuu.ChiTietSanPham)
                          .FirstOrDefault(p => p.maPBH == id);

            if (phieu == null) return HttpNotFound();

            return PartialView("_DetailsPartial", phieu);
        }

        // 3. XỬ LÝ YÊU CẦU - GET (Hiển thị Form trong Modal)
        public ActionResult Edit(int id)
        {
            var phieu = db.PhieuBaoHanhs.Find(id);
            if (phieu == null) return HttpNotFound();

            var listStatus = new List<string> { "Chờ tiếp nhận", "Đang xử lý", "Hoàn thành", "Từ chối" };
            ViewBag.TrangThaiList = new SelectList(listStatus, phieu.trangThai);

            return PartialView("_EditPartial", phieu);
        }

        // 4. XỬ LÝ YÊU CẦU - POST (AJAX + Gửi Mail)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Edit(PhieuBaoHanh model)
        {
            try
            {
                var phieu = db.PhieuBaoHanhs.Find(model.maPBH);
                if (phieu != null)
                {
                    // 1. Cập nhật thông tin
                    phieu.trangThai = model.trangThai;
                    phieu.ketQuaXuLy = model.ketQuaXuLy;

                    if (Session["MaNhanVien"] != null)
                    {
                        phieu.maNV = (int)Session["MaNhanVien"];
                    }

                    db.SaveChanges(); // Lưu vào database trước

                    // 2. LOGIC GỬI EMAIL TỰ ĐỘNG
                    if (model.trangThai == "Hoàn thành" || model.trangThai == "Từ chối")
                    {
                        // Tìm thông tin khách hàng để lấy Email
                        // Phải query ngược từ SanPhamSoHuu vì trong bảng PhieuBaoHanh không lưu trực tiếp Email
                        var khachHang = db.SanPhamSoHuus
                                          .Include(s => s.KhachHang)
                                          .FirstOrDefault(s => s.maSPSH == phieu.maSPSH)?.KhachHang;

                        if (khachHang != null && !string.IsNullOrEmpty(khachHang.email))
                        {
                            string subject = $"[ShopTheThao] Cập nhật yêu cầu bảo hành #{phieu.maPBH}";
                            string content = "";

                            if (model.trangThai == "Hoàn thành")
                            {
                                content = $"<h3>Xin chào {khachHang.hoTen},</h3>" +
                                          $"<p>Yêu cầu bảo hành số <b>#{phieu.maPBH}</b> của bạn đã được xử lý <b>HOÀN THÀNH</b>.</p>" +
                                          $"<p><b>Kết quả/Ghi chú:</b> {phieu.ketQuaXuLy}</p>" +
                                          $"<p>Vui lòng ghé cửa hàng để nhận lại sản phẩm hoặc chờ nhân viên liên hệ giao hàng.</p>" +
                                          $"<p>Cảm ơn bạn!</p>";
                            }
                            else // Từ chối
                            {
                                content = $"<h3>Xin chào {khachHang.hoTen},</h3>" +
                                          $"<p>Rất tiếc, yêu cầu bảo hành số <b>#{phieu.maPBH}</b> của bạn đã bị <b>TỪ CHỐI</b>.</p>" +
                                          $"<p><b>Lý do:</b> {phieu.ketQuaXuLy}</p>" +
                                          $"<p>Mọi thắc mắc xin vui lòng liên hệ hotline.</p>";
                            }

                            // Gọi Helper gửi mail
                            new MailHelper().SendMail(khachHang.email, subject, content);
                        }
                    }

                    return Json(new { success = true, message = "Đã cập nhật và gửi thông báo cho khách hàng!" });
                }
                return Json(new { success = false, message = "Lỗi: Không tìm thấy phiếu." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult TuChoiBaoHanh(int id, string lyDoTuChoi)
        {
            try
            {
                var phieu = db.PhieuBaoHanhs.Find(id);
                if (phieu != null)
                {
                    // 1. Cập nhật trạng thái và lý do
                    phieu.trangThai = "Từ chối"; // Hoặc "Đã hủy" tùy quy ước của em

                    // Lưu ý: Em cần đảm bảo bảng PhieuBaoHanh đã có cột 'ketQuaXuLy' 
                    // hoặc cột 'lyDoTuChoi' (như thầy hướng dẫn thêm cột mới ở bài trước).
                    // Ở đây thầy dùng tạm 'ketQuaXuLy' để lưu lý do nhé.
                    phieu.ketQuaXuLy = "Lý do từ chối: " + lyDoTuChoi;

                    if (Session["MaNhanVien"] != null)
                    {
                        phieu.maNV = (int)Session["MaNhanVien"];
                    }

                    db.SaveChanges();

                    // 2. Gửi Email thông báo cho khách
                    // (Logic tìm khách hàng giống hệt hàm Edit của em)
                    var khachHang = db.SanPhamSoHuus
                                      .Include(s => s.KhachHang)
                                      .FirstOrDefault(s => s.maSPSH == phieu.maSPSH)?.KhachHang;

                    if (khachHang != null && !string.IsNullOrEmpty(khachHang.email))
                    {
                        string subject = $"[ShopTheThao] Thông báo về yêu cầu bảo hành #{phieu.maPBH}";
                        string content = $@"
                            <h3>Xin chào {khachHang.hoTen},</h3>
                            <p>Chúng tôi rất tiếc phải thông báo rằng yêu cầu bảo hành số <b>#{phieu.maPBH}</b> của bạn đã bị <b>TỪ CHỐI</b>.</p>
                            <p><b>Lý do:</b> {lyDoTuChoi}</p>
                            <p>Nếu bạn có thắc mắc hoặc muốn bổ sung thông tin, vui lòng đăng nhập vào website và gửi lại yêu cầu, hoặc liên hệ hotline để được hỗ trợ.</p>
                            <br/>
                            <p>Trân trọng,<br/>Đội ngũ CSKH ShopTheThao.</p>";

                        new MailHelper().SendMail(khachHang.email, subject, content);
                    }

                    return Json(new { success = true, message = "Đã từ chối và gửi mail thông báo cho khách hàng." });
                }
                else
                {
                    return Json(new { success = false, message = "Không tìm thấy phiếu bảo hành." });
                }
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