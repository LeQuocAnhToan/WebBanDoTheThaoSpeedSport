using DoAnLapTrinhWeb.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using PagedList;

namespace DoAnLapTrinhWeb.Controllers
{
    public class AccountController : Controller
    {
        private ShopTheThao_Online1Entities db = new ShopTheThao_Online1Entities();

        private KhachHang GetCustomer()
        {
            if (Session["MaKhachHang"] == null) return null;
            int maKH = (int)Session["MaKhachHang"];
            return db.KhachHangs.FirstOrDefault(k => k.maKH == maKH);
        }

        public ActionResult HoSoCaNhan()
        {
            var khachhang = GetCustomer();
            if (khachhang == null) return RedirectToAction("DangNhap", "DoAn_User");

            var viewModel = new AccountProfileViewModel
            {
                HoTen = khachhang.hoTen,
                Email = khachhang.email,
                SoDienThoai = khachhang.sdt,
                DiaChi = khachhang.diaChi
            };
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult HoSoCaNhan(AccountProfileViewModel model)
        {
            var khachhang = GetCustomer();
            if (khachhang == null) return RedirectToAction("DangNhap", "DoAn_User");

            if (!ModelState.IsValid)
            {
                model.Email = khachhang.email;
                return View(model);
            }

            khachhang.hoTen = model.HoTen;
            khachhang.sdt = model.SoDienThoai;
            khachhang.diaChi = model.DiaChi;
            Session["UserName"] = model.HoTen;

            db.Entry(khachhang).State = EntityState.Modified;
            db.SaveChanges();

            TempData["SuccessMessage"] = "Cập nhật thông tin thành công!";
            return RedirectToAction("HoSoCaNhan");
        }

        public ActionResult DonHangCuaToi(int? page)
        {
            var khachhang = GetCustomer();
            if (khachhang == null) return RedirectToAction("DangNhap", "DoAn_User");

            int pageSize = 5;
            int pageNumber = (page ?? 1);

            var donHangs = db.DonHangs
                             .Where(d => d.maKH == khachhang.maKH)
                             .OrderByDescending(d => d.ngayDat)
                             .ToList();

            return View(donHangs.ToPagedList(pageNumber, pageSize));
        }

        public ActionResult ChiTietDonHang(int id)
        {
            var khachhang = GetCustomer();
            if (khachhang == null) return RedirectToAction("DangNhap", "DoAn_User");

            var donHang = db.DonHangs
                            .Include(d => d.ThanhToans)
                            .FirstOrDefault(d => d.maDH == id && d.maKH == khachhang.maKH);

            if (donHang == null) return HttpNotFound();

            var sanPhamsTrongDon = from ctdh in db.ChiTietDonHangs
                                   join ctsp in db.ChiTietSanPhams on ctdh.maCTSP equals ctsp.maCTSP
                                   join sp in db.SanPhams on ctsp.maSP equals sp.maSP
                                   where ctdh.maDH == id
                                   select new ChiTietDonHangViewModel.ChiTietSanPhamViewModel()
                                   {
                                       maCTSP = ctsp.maCTSP,
                                       maSP = sp.maSP,
                                       tenSP = sp.tenSP,
                                       hinhAnhCT = ctsp.hinhAnhCT,
                                       kichCo = ctsp.kichCo,
                                       mauSac = ctsp.mauSac,
                                       soLuong = ctdh.soLuong,
                                       donGiaTaiThoiDiemMua = ctdh.donGiaTaiThoiDiemMua
                                   };

            var viewModel = new ChiTietDonHangViewModel();
            viewModel.DonHang = donHang;
            viewModel.SanPhamsTrongDon = sanPhamsTrongDon.ToList();

            ViewBag.Title = "Chi Tiết Đơn Hàng #" + donHang.maDH;
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult HuyDonHang(int id)
        {
            var khachhang = GetCustomer();
            if (khachhang == null) return RedirectToAction("DangNhap", "DoAn_User");

            var donHang = db.DonHangs.FirstOrDefault(d => d.maDH == id && d.maKH == khachhang.maKH);

            if (donHang != null)
            {
                if (donHang.trangThai == "Chờ xác nhận")
                {
                    donHang.trangThai = "Đã hủy";

                    db.SaveChanges();
                    TempData["SuccessMessage"] = "Đơn hàng #" + id + " đã được hủy thành công.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Không thể hủy đơn hàng này (Đã được xử lý).";
                }
            }
            return RedirectToAction("ChiTietDonHang", new { id = id });
        }

        [HttpPost]
        public JsonResult GuiDanhGia(int maDH, int maSP, int soSao, string noiDung)
        {
            var kh = GetCustomer();
            // Trả về 'msg' thay vì 'message' để khớp với JS
            if (kh == null) return Json(new { success = false, msg = "Vui lòng đăng nhập để đánh giá." });

            try
            {
                // 1. Kiểm tra xem khách đã mua sản phẩm này trong đơn hàng này chưa (Bảo mật)
                var checkMua = db.ChiTietDonHangs.Any(ct => ct.maDH == maDH && ct.ChiTietSanPham.maSP == maSP);
                if (!checkMua)
                {
                    return Json(new { success = false, msg = "Bạn chưa mua sản phẩm này trong đơn hàng tương ứng!" });
                }

                // 2. Kiểm tra đã đánh giá chưa (Tránh spam)
                // Lưu ý: Nếu DB em ko có cột maDH trong bảng DanhGia thì bỏ điều kiện 'd.maDH == maDH' đi
                var checkDaDanhGia = db.DanhGias.FirstOrDefault(d => d.maSP == maSP && d.maKH == kh.maKH && d.maDH == maDH);

                if (checkDaDanhGia != null)
                {
                    return Json(new { success = false, msg = "Bạn đã đánh giá sản phẩm này rồi!" });
                }

                // 3. Lưu đánh giá
                DanhGia dg = new DanhGia();
                dg.maDH = maDH; // (Nếu DB có cột này)
                dg.maSP = maSP;
                dg.maKH = kh.maKH;
                dg.soSao = soSao;
                dg.noiDung = noiDung;
                dg.ngayGui = DateTime.Now; // Hoặc ngayDanhGia tùy tên cột
                dg.trangThai = "Hiển thị";

                db.DanhGias.Add(dg);
                db.SaveChanges();

                return Json(new { success = true, msg = "Cảm ơn bạn đã đánh giá sản phẩm!" });
            }
            catch (Exception ex)
            {
                // In lỗi chi tiết ra để debug (F12 -> Network -> Preview để xem)
                return Json(new { success = false, msg = "Lỗi hệ thống: " + ex.Message + " - " + ex.InnerException?.Message });
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
