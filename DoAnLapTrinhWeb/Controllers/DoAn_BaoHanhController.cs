using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using DoAnLapTrinhWeb.Models;

namespace DoAnLapTrinhWeb.Controllers
{
    public class BaoHanhController : Controller
    {
        private ShopTheThao_Online1Entities db = new ShopTheThao_Online1Entities();

        public ActionResult Index()
        {
            if (Session["MaKhachHang"] == null)
            {
                return RedirectToAction("DangNhap", "DoAn_User");
            }

            int maKH = (int)Session["MaKhachHang"];

            var danhSach = (from sh in db.SanPhamSoHuus
                            join ct in db.ChiTietSanPhams on sh.maCTSP equals ct.maCTSP
                            join sp in db.SanPhams on ct.maSP equals sp.maSP
                            join pbh in db.PhieuBaoHanhs on sh.maSPSH equals pbh.maSPSH into pbhGroup
                            from p in pbhGroup.OrderByDescending(x => x.ngayYeuCau).Take(1).DefaultIfEmpty()
                            where sh.maKH == maKH
                            select new BaoHanhViewModel
                            {
                                MaSPSH = sh.maSPSH,
                                TenSanPham = sp.tenSP,
                                HinhAnh = ct.hinhAnhCT != null ? ct.hinhAnhCT : sp.tenSP,
                                KichCo = ct.kichCo,
                                MauSac = ct.mauSac,
                                NgayMua = sh.ngayMua,
                                NgayHetHan = sh.ngayHetHanBaoHanh,
                                TrangThaiPhieu = (p != null) ? p.trangThai : ""
                            }).OrderByDescending(x => x.NgayMua).ToList();

            return View(danhSach);
        }

        [HttpGet]
        public ActionResult TaoPhieu(int id)
        {
            if (Session["MaKhachHang"] == null) return RedirectToAction("DangNhap", "DoAn_User");

            var spSoHuu = db.SanPhamSoHuus.Find(id);
            int maKH = (int)Session["MaKhachHang"];

            if (spSoHuu == null || spSoHuu.maKH != maKH)
            {
                TempData["Error"] = "Sản phẩm không tồn tại hoặc không thuộc về bạn.";
                return RedirectToAction("Index");
            }

            if (spSoHuu.ngayHetHanBaoHanh < DateTime.Now)
            {
                TempData["Error"] = "Sản phẩm này đã hết hạn bảo hành, không thể tạo phiếu.";
                return RedirectToAction("Index");
            }

            var phieuDangXuLy = db.PhieuBaoHanhs.FirstOrDefault(p => p.maSPSH == id && p.trangThai != "Hoàn thành" && p.trangThai != "Từ chối");
            if (phieuDangXuLy != null)
            {
                TempData["Error"] = "Sản phẩm này đang có phiếu bảo hành đang xử lý.";
                return RedirectToAction("Index");
            }

            return View(spSoHuu);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult TaoPhieu(int maSPSH, string moTaLoi, IEnumerable<HttpPostedFileBase> fHinhAnh, List<string> imageNotes)
        {
            if (Session["MaKhachHang"] == null) return RedirectToAction("DangNhap", "DoAn_User");

            string chuoiTenAnh = "";
            string moTaChiTietAnh = "";

            if (fHinhAnh != null && fHinhAnh.Count() > 0)
            {
                string folderPath = Server.MapPath("~/Images/baohanh/");
                if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);

                int i = 0;
                foreach (var file in fHinhAnh)
                {
                    if (file != null && file.ContentLength > 0)
                    {
                        string fileName = "BH-" + Guid.NewGuid() + Path.GetExtension(file.FileName);
                        string path = Path.Combine(folderPath, fileName);
                        file.SaveAs(path);

                        chuoiTenAnh += fileName + ";";

                        string note = (imageNotes != null && imageNotes.Count > i) ? imageNotes[i] : "Không chú thích";
                        moTaChiTietAnh += $"\n- Ảnh {i + 1} ({note}): Đã đính kèm.";

                        i++;
                    }
                }
            }

            PhieuBaoHanh phieu = new PhieuBaoHanh();
            phieu.maSPSH = maSPSH;
            phieu.ngayYeuCau = DateTime.Now;
            phieu.moTaLoi = moTaLoi + "\n\n[CHI TIẾT ẢNH]:" + moTaChiTietAnh;
            phieu.hinhAnh = !string.IsNullOrEmpty(chuoiTenAnh) ? chuoiTenAnh : "no-image.jpg";
            phieu.trangThai = "Chờ tiếp nhận";

            db.PhieuBaoHanhs.Add(phieu);
            db.SaveChanges();

            TempData["SuccessMessage"] = "Gửi yêu cầu thành công! Đã gửi " + (fHinhAnh?.Count() ?? 0) + " ảnh minh họa.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult TraCuuHoaDon(int maHoaDonTimKiem)
        {
            if (Session["MaKhachHang"] == null) return RedirectToAction("DangNhap", "DoAn_User");

            var donHang = db.DonHangs.FirstOrDefault(d => d.maDH == maHoaDonTimKiem);

            if (donHang == null)
            {
                TempData["Error"] = "Không tìm thấy hóa đơn #" + maHoaDonTimKiem;
                return RedirectToAction("Index");
            }

            var listSanPham = (from ct in db.ChiTietDonHangs
                               join spCT in db.ChiTietSanPhams on ct.maCTSP equals spCT.maCTSP
                               join sp in db.SanPhams on spCT.maSP equals sp.maSP
                               where ct.maDH == maHoaDonTimKiem
                               select new BaoHanhViewModel
                               {
                                   TenSanPham = sp.tenSP,
                                   KichCo = spCT.kichCo,
                                   MauSac = spCT.mauSac,
                                   HinhAnh = spCT.hinhAnhCT,
                                   NgayMua = donHang.ngayDat ?? DateTime.Now,
                                   MaSPSH = ct.maCTSP,
                                   TrangThaiPhieu = maHoaDonTimKiem.ToString()
                               }).ToList();

            ViewBag.MaHoaDon = maHoaDonTimKiem;
            return View("KetQuaTraCuu", listSanPham);
        }

        public ActionResult KichHoatVaBaoHanh(int maDH, int maCTSP)
        {
            if (Session["MaKhachHang"] == null) return RedirectToAction("DangNhap", "DoAn_User");
            int maKH = (int)Session["MaKhachHang"];

            var spSoHuu = db.SanPhamSoHuus.FirstOrDefault(s => s.maKH == maKH && s.maCTSP == maCTSP && s.maCTDH == maDH);

            if (spSoHuu == null)
            {
                var donHang = db.DonHangs.Find(maDH);
                spSoHuu = new SanPhamSoHuu
                {
                    maKH = maKH,
                    maCTSP = maCTSP,
                    ngayMua = donHang.ngayDat ?? DateTime.Now,
                    ngayHetHanBaoHanh = (donHang.ngayDat ?? DateTime.Now).AddMonths(12),
                    giaTriThuMuaUocTinh = 0
                };
                db.SanPhamSoHuus.Add(spSoHuu);
                db.SaveChanges();
            }

            return RedirectToAction("TaoPhieu", new { id = spSoHuu.maSPSH });
        }

    }
}
