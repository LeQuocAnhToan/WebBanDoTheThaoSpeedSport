using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using DoAnLapTrinhWeb.Models;

namespace DoAnLapTrinhWeb.Controllers
{
    public class YeuThichController : Controller
    {
        private ShopTheThao_Online1Entities db = new ShopTheThao_Online1Entities();

        // 1. Lấy danh sách từ Session
        private List<YeuThichViewModel> LayDanhSachYeuThich()
        {
            var lstYeuThich = Session["YeuThich"] as List<YeuThichViewModel>;
            if (lstYeuThich == null)
            {
                lstYeuThich = new List<YeuThichViewModel>();
                Session["YeuThich"] = lstYeuThich;
            }
            return lstYeuThich;
        }

        // 2. Đồng bộ từ Session xuống CSDL (Khi đã đăng nhập)
        private void CapNhatYeuThichVaoCSDL(int maKH, List<YeuThichViewModel> lstYeuThich)
        {
            // Xóa danh sách cũ trong DB
            var listCu = db.YeuThiches.Where(y => y.maKH == maKH).ToList();
            db.YeuThiches.RemoveRange(listCu);
            db.SaveChanges();

            // Thêm danh sách mới vào DB
            foreach (var item in lstYeuThich)
            {
                YeuThich yt = new YeuThich();
                yt.maKH = maKH;
                yt.maCTSP = item.MaChiTietSP; // Lưu maCTSP theo đúng thiết kế SQL
                yt.ngayThem = DateTime.Now;
                db.YeuThiches.Add(yt);
            }
            db.SaveChanges();
        }

        // 3. Hiển thị trang Yêu thích
        public ActionResult Index()
        {
            var lstYeuThich = LayDanhSachYeuThich();
            return View(lstYeuThich);
        }

        // 4. Thêm vào yêu thích (Xử lý AJAX)
        [HttpPost]
        public ActionResult ThemYeuThich(int maSP)
        {
            try
            {
                // Tìm biến thể đầu tiên của sản phẩm (Ví dụ: Size S, Màu Đỏ)
                var ctsp = db.ChiTietSanPhams.FirstOrDefault(x => x.maSP == maSP);

                if (ctsp == null)
                {
                    return Json(new { success = false, message = "Sản phẩm này hiện chưa có hàng!" });
                }

                var lstYeuThich = LayDanhSachYeuThich();

                // Kiểm tra xem đã có trong danh sách chưa
                if (!lstYeuThich.Any(x => x.MaChiTietSP == ctsp.maCTSP))
                {
                    var sp = db.SanPhams.Find(ctsp.maSP);

                    YeuThichViewModel item = new YeuThichViewModel()
                    {
                        MaChiTietSP = ctsp.maCTSP,
                        MaSanPham = sp.maSP,
                        TenSanPham = sp.tenSP,
                        HinhAnh = ctsp.hinhAnhCT,
                        DonGia = ctsp.giaBan,
                        Size = ctsp.kichCo,
                        MauSac = ctsp.mauSac
                    };

                    lstYeuThich.Add(item);

                    // Nếu đang đăng nhập -> Lưu ngay xuống DB
                    if (Session["MaKhachHang"] != null)
                    {
                        CapNhatYeuThichVaoCSDL((int)Session["MaKhachHang"], lstYeuThich);
                    }

                    return Json(new { success = true, message = "Đã thêm vào mục yêu thích!" });
                }
                else
                {
                    return Json(new { success = false, message = "Sản phẩm này đã có trong mục yêu thích!" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        // 5. Xóa khỏi yêu thích
        public ActionResult XoaYeuThich(int id) // id là MaChiTietSP
        {
            var lstYeuThich = LayDanhSachYeuThich();
            var item = lstYeuThich.FirstOrDefault(x => x.MaChiTietSP == id);
            if (item != null)
            {
                lstYeuThich.Remove(item);
                if (Session["MaKhachHang"] != null)
                {
                    CapNhatYeuThichVaoCSDL((int)Session["MaKhachHang"], lstYeuThich);
                }
            }
            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}