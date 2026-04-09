using DoAnLapTrinhWeb.Filters;
using DoAnLapTrinhWeb.Models;
using PagedList;
using System;
using System.Collections.Generic;
using System.Data.Entity; // Cần để dùng .Include
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace DoAnLapTrinhWeb.Areas.Admin.Controllers
{
    [PhanQuyenKiemTra(MaQuyen = new int[] { RoleConst.QuanLy, RoleConst.BanHang })]
    public class QuanLyDonHangController : Controller
    {
        private ShopTheThao_Online1Entities db = new ShopTheThao_Online1Entities();

        // 1. DANH SÁCH ĐƠN HÀNG
        public ActionResult Index(int? page,int ?maKH)
        {
            ViewBag.Title = "Quản lý Đơn Hàng";
            ViewBag.Menu = "Orders";

            int pageSize = 10;
            int pageNumber = (page ?? 1);

            // 1. Lấy tất cả đơn hàng
            var query = db.DonHangs
                          .Include(d => d.KhachHang)
                          .Include(d => d.ThanhToans)
                          .AsQueryable(); // Chuyển sang IQueryable để lọc động

            // 2. NẾU CÓ MÃ KHÁCH HÀNG -> LỌC THEO KHÁCH
            if (maKH != null)
            {
                query = query.Where(d => d.maKH == maKH);

                // Lấy tên khách để hiển thị thông báo cho đẹp
                var tenKhach = db.KhachHangs.Find(maKH)?.hoTen;
                ViewBag.ThongBaoLoc = $"Đang hiển thị lịch sử đơn hàng của khách: {tenKhach}";
            }

            // 3. Sắp xếp và Phân trang
            var list = query.OrderByDescending(d => d.maDH).ToPagedList(pageNumber, pageSize);

            // Lưu lại maKH để khi chuyển trang (Page 2, 3...) không bị mất lọc
            ViewBag.MaKH = maKH;

            return View(list);
        }

        // 2. CHI TIẾT ĐƠN HÀNG (Modal)
        public ActionResult Details(int id)
        {
            // Tìm đơn hàng và Load tất cả thông tin liên quan: 
            // - Khách hàng
            // - Chi tiết đơn hàng -> Sản phẩm
            // - Thanh toán
            // - Đánh giá (Mới thêm)
            var donHang = db.DonHangs
                            .Include(d => d.KhachHang)
                            .Include(d => d.ChiTietDonHangs.Select(ct => ct.ChiTietSanPham.SanPham))
                            .Include(d => d.ThanhToans)
                            .Include(d => d.DanhGias) // <--- THẦY THÊM DÒNG NÀY ĐỂ LẤY ĐÁNH GIÁ
                            .FirstOrDefault(d => d.maDH == id);

            if (donHang == null) return HttpNotFound();
            return PartialView("_DetailsPartial", donHang);
        }

        // 3. CẬP NHẬT TRẠNG THÁI (GET)
        public ActionResult Edit(int id)
        {
            var donHang = db.DonHangs.Include(d => d.ThanhToans).FirstOrDefault(d => d.maDH == id);
            if (donHang == null) return HttpNotFound();

            var listStatusDH = new List<string> { "Chờ xác nhận", "Đã xác nhận", "Đang giao", "Đã giao", "Đã hủy" };
            ViewBag.TrangThaiDH = new SelectList(listStatusDH, donHang.trangThai);

            var tt = donHang.ThanhToans.FirstOrDefault();
            string statusTT = tt != null ? tt.trangThai : "ChuaThanhToan";

            var listStatusTT = new List<SelectListItem>
            {
                new SelectListItem { Value = "ChuaThanhToan", Text = "Chưa thanh toán" },
                new SelectListItem { Value = "DaThanhToan", Text = "Đã thanh toán" },
                new SelectListItem { Value = "Loi", Text = "Lỗi giao dịch" }
            };
            ViewBag.TrangThaiTT = new SelectList(listStatusTT, "Value", "Text", statusTT);

            return PartialView("_EditPartial", donHang);
        }

        // 4. XỬ LÝ CẬP NHẬT (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Edit(int maDH, string trangThaiDH, string trangThaiTT)
        {
            try
            {
                var donHang = db.DonHangs.Include(d => d.ThanhToans).FirstOrDefault(d => d.maDH == maDH);
                if (donHang != null)
                {
                    donHang.trangThai = trangThaiDH;

                    var thanhToan = donHang.ThanhToans.FirstOrDefault();
                    if (thanhToan != null)
                    {
                        thanhToan.trangThai = trangThaiTT;
                        // Nếu chuyển sang "Đã thanh toán" thì cập nhật ngày luôn cho chuẩn
                        if (trangThaiTT == "DaThanhToan" && thanhToan.ngayThanhToan == null)
                        {
                            thanhToan.ngayThanhToan = DateTime.Now;
                        }
                    }

                    db.SaveChanges();
                    return Json(new { success = true, message = "Cập nhật đơn hàng thành công!" });
                }
                return Json(new { success = false, message = "Không tìm thấy đơn hàng." });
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