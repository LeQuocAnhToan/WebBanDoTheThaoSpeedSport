using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Data.Entity;
using DoAnLapTrinhWeb.Models;
using PagedList;

namespace DoAnLapTrinhWeb.Controllers
{
    public class DoAn_ShopController : Controller
    {
        private ShopTheThao_Online1Entities db = new ShopTheThao_Online1Entities();

        public ActionResult Index()
        {
            return View();
        }

        [ChildActionOnly]
        public ActionResult NavPartial()
        {
            var danhMucs = db.DanhMucs.OrderBy(d => d.tenDM).ToList();
            var viewModel = new List<NavMenuViewModel>();

            foreach (var dm in danhMucs)
            {
                var cacHangCon = db.SanPhams
                                   .Where(sp => sp.maDM == dm.maDM)
                                   .Select(sp => sp.ThuongHieu)
                                   .Distinct()
                                   .ToList();

                viewModel.Add(new NavMenuViewModel
                {
                    DanhMucCha = dm,
                    CacHangCon = cacHangCon
                });
            }
            return PartialView(viewModel);
        }

        [ChildActionOnly]
        public ActionResult FlashSalePartial()
        {
            var sanPhamsKM = db.SanPhams
                               .Include(s => s.DanhMuc)
                               .Include(s => s.ChiTietSanPhams)
                               .Where(s => s.ChiTietSanPhams.Any(ct => ct.giaGoc != null && ct.giaBan < ct.giaGoc))
                               .ToList()
                               .OrderByDescending(s => {
                                   var variant = s.ChiTietSanPhams
                                          .Where(ct => ct.giaGoc != null && ct.giaBan < ct.giaGoc)
                                          .OrderByDescending(ct => ct.giaGoc - ct.giaBan)
                                          .FirstOrDefault();
                                   return variant != null ? (variant.giaGoc - variant.giaBan) : 0;
                               })
                               .Take(8)
                               .ToList();

            return PartialView(sanPhamsKM);
        }

        public ActionResult SliderPartial() { return PartialView(); }
        public ActionResult DichVuDacBiet() { return PartialView(); }
        public ActionResult FooterPartial() { return PartialView(); }

        [ChildActionOnly]
        public ActionResult DanhMucPartial()
        {
            var danhMucs = db.DanhMucs.ToList();
            return PartialView(danhMucs);
        }

        public ActionResult SanPhamHotPartial()
        {
            var sanPhams = db.SanPhams
                             .Include(s => s.DanhMuc)
                             .Include(s => s.ChiTietSanPhams)
                             .OrderByDescending(s => s.maSP)
                             .Take(12)
                             .ToList();
            return PartialView(sanPhams);
        }

        public ActionResult SanPham(string tuKhoa, List<int> brandIds, List<string> mauSacIds, List<string> priceRanges, int? categoryId, string sortOrder, int? page)
        {
            if (!string.IsNullOrEmpty(tuKhoa))
            {
                string k = tuKhoa.ToLower().Trim();

                if (k.Contains("bảo hành") || k.Contains("đổi trả") || k.Contains("hoàn tiền"))
                    return RedirectToAction("ChinhSachDoiTra");

                if (k.Contains("thu mua") || k.Contains("bán lại") || k.Contains("đồ cũ"))
                    return RedirectToAction("ChinhSachThuMua");

                if (k.Contains("vận chuyển") || k.Contains("giao hàng") || k.Contains("ship"))
                    return RedirectToAction("ChinhSachVanChuyen");

                if (k.Contains("thanh toán") || k.Contains("chuyển khoản") || k.Contains("ngân hàng"))
                    return RedirectToAction("ChinhSachThanhToan");

                if (k.Contains("liên hệ") || k.Contains("địa chỉ") || k.Contains("hotline"))
                    return RedirectToAction("LienHe");

                if (k.Contains("giới thiệu") || k.Contains("về chúng tôi"))
                    return RedirectToAction("VeSpeedSport");

                if (k.Contains("hướng dẫn") || k.Contains("cách mua"))
                    return RedirectToAction("HuongDanMuaHang");
            }

            IQueryable<SanPham> query = db.SanPhams
                                    .Include(s => s.DanhMuc)
                                    .Include(s => s.ThuongHieu)
                                    .Include(s => s.ChiTietSanPhams);

            if (!string.IsNullOrEmpty(tuKhoa))
            {
                query = query.Where(p => p.tenSP.Contains(tuKhoa));

                ViewBag.TenDanhMuc = "Kết quả tìm kiếm: " + tuKhoa;
                ViewBag.TuKhoa = tuKhoa;
                ViewBag.CurrentCategoryId = null;
            }
            else if (categoryId != null)
            {
                query = query.Where(p => p.maDM == categoryId);

                var dm = db.DanhMucs.Find(categoryId);
                ViewBag.TenDanhMuc = dm != null ? dm.tenDM : "Sản Phẩm";
                ViewBag.CurrentCategoryId = categoryId;
            }
            else
            {
                ViewBag.TenDanhMuc = "Tất Cả Sản Phẩm";
                ViewBag.CurrentCategoryId = null;
            }

            if (brandIds != null && brandIds.Any())
            {
                query = query.Where(p => brandIds.Contains(p.maTH));
            }

            if (mauSacIds != null && mauSacIds.Any())
            {
                query = query.Where(p => p.ChiTietSanPhams.Any(ct => mauSacIds.Contains(ct.mauSac)));
            }

            var listAll = query.ToList();
            var listFiltered = listAll;

            if (priceRanges != null && priceRanges.Any())
            {
                listFiltered = listAll.Where(p => {
                    var variants = p.ChiTietSanPhams;
                    if (priceRanges.Contains("under500") && variants.Any(v => v.giaBan < 500000)) return true;
                    if (priceRanges.Contains("500to1000") && variants.Any(v => v.giaBan >= 500000 && v.giaBan <= 1000000)) return true;
                    if (priceRanges.Contains("over1000") && variants.Any(v => v.giaBan > 1000000)) return true;
                    return false;
                }).ToList();
            }

            switch (sortOrder)
            {
                case "name_asc": listFiltered = listFiltered.OrderBy(s => s.tenSP).ToList(); break;
                case "name_desc": listFiltered = listFiltered.OrderByDescending(s => s.tenSP).ToList(); break;
                case "price_asc": listFiltered = listFiltered.OrderBy(s => s.ChiTietSanPhams.FirstOrDefault()?.giaBan ?? 0).ToList(); break;
                case "price_desc": listFiltered = listFiltered.OrderByDescending(s => s.ChiTietSanPhams.FirstOrDefault()?.giaBan ?? 0).ToList(); break;
                default: listFiltered = listFiltered.OrderByDescending(s => s.maSP).ToList(); break;
            }

            int pageSize = 9;
            int pageNumber = (page ?? 1);

            var viewModel = new SanPhamFilterViewModel();
            viewModel.SanPhams = listFiltered.ToPagedList(pageNumber, pageSize);

            viewModel.TatCaThuongHieus = db.ThuongHieux.ToList();
            viewModel.TatCaMauSacs = db.ChiTietSanPhams.Where(ct => ct.mauSac != null).Select(ct => ct.mauSac).Distinct().ToList();

            viewModel.SelectedThuongHieus = brandIds ?? new List<int>();
            viewModel.SelectedMauSacs = mauSacIds ?? new List<string>();
            viewModel.SelectedPriceRanges = priceRanges ?? new List<string>();
            viewModel.CurrentSort = sortOrder;

            ViewBag.Page = pageNumber;

            return View(viewModel);
        }

        [ChildActionOnly]
        public ActionResult SanPhamCuPartial()
        {
            var list = db.SanPhamDaQuaSuDungs
                         .Where(s => s.soLuongTon > 0)
                         .OrderByDescending(s => s.maSPDD)
                         .Take(4)
                         .ToList();
            return PartialView(list);
        }

        public ActionResult SanPhamDaQuaSuDung(int? page)
        {
            ViewBag.Title = "Sản Phẩm Tái Thương Mại ";

            int pageSize = 12;
            int pageNumber = (page ?? 1);

            var list = db.SanPhamDaQuaSuDungs
                         .Where(s => s.soLuongTon > 0)
                         .OrderByDescending(s => s.maSPDD)
                         .ToList();

            return View(list);
        }

        public ActionResult ChiTietSanPhamCu(int id)
        {
            var item = db.SanPhamDaQuaSuDungs.Find(id);
            if (item == null) return HttpNotFound();

            return View(item);
        }

        public ActionResult SanPhamTheoDanhMuc(int id)
        {
            return RedirectToAction("SanPham", new { categoryId = id });
        }

        public ActionResult KhuyenMai()
        {
            ViewBag.Title = "Sản Phẩm Khuyến Mãi";
            var danhSachKhuyenMai = db.SanPhams
                .Include(s => s.DanhMuc)
                .Include(s => s.ChiTietSanPhams)
                .Where(s => s.ChiTietSanPhams.Any(ct => ct.giaGoc != null && ct.giaBan < ct.giaGoc))
                .OrderByDescending(s => s.maSP)
                .ToList();
            return View(danhSachKhuyenMai);
        }

        public ActionResult ChiTietSanPham(int? id)
        {
            if (id == null) return RedirectToAction("SanPham", "DoAn_Shop");

            ChiTietSanPhamViewModel viewModel = new ChiTietSanPhamViewModel();

            viewModel.SanPhamCha = db.SanPhams
                                     .Include(s => s.ThuongHieu)
                                     .Include(s => s.DanhMuc)
                                     .FirstOrDefault(s => s.maSP == id.Value);

            if (viewModel.SanPhamCha == null) return HttpNotFound();

            viewModel.BienTheCon = db.ChiTietSanPhams
                                     .Where(ct => ct.maSP == id.Value && ct.soLuongTon > 0)
                                     .ToList();

            viewModel.CacSize = viewModel.BienTheCon.Where(ct => ct.kichCo != null).Select(ct => ct.kichCo).Distinct().ToList();
            viewModel.CacMauSac = viewModel.BienTheCon.Where(ct => ct.mauSac != null).Select(ct => ct.mauSac).Distinct().ToList();

            int maDanhMuc = viewModel.SanPhamCha.maDM;
            int maSP_HienTai = viewModel.SanPhamCha.maSP;
            viewModel.SanPhamTuongTu = db.SanPhams
                                         .Include(s => s.DanhMuc)
                                         .Include(s => s.ChiTietSanPhams)
                                         .Where(s => s.maDM == maDanhMuc && s.maSP != maSP_HienTai)
                                         .OrderByDescending(s => s.maSP)
                                         .Take(4)
                                         .ToList();

            return View(viewModel);
        }

        public ActionResult _QuickViewPartial(int? id)
        {
            if (id == null) return new HttpStatusCodeResult(System.Net.HttpStatusCode.BadRequest);

            ChiTietSanPhamViewModel viewModel = new ChiTietSanPhamViewModel();
            viewModel.SanPhamCha = db.SanPhams.Include(s => s.ThuongHieu).FirstOrDefault(s => s.maSP == id.Value);

            if (viewModel.SanPhamCha == null) return HttpNotFound();

            viewModel.BienTheCon = db.ChiTietSanPhams.Where(ct => ct.maSP == id.Value && ct.soLuongTon > 0).ToList();
            viewModel.CacSize = viewModel.BienTheCon.Where(ct => ct.kichCo != null).Select(ct => ct.kichCo).Distinct().ToList();
            viewModel.CacMauSac = viewModel.BienTheCon.Where(ct => ct.mauSac != null).Select(ct => ct.mauSac).Distinct().ToList();

            return PartialView("_QuickViewPartial", viewModel);
        }

        public ActionResult VeSpeedSport() { ViewBag.Title = "Về SpeedSport"; return View(); }
        public ActionResult ChinhSachVanChuyen() { ViewBag.Title = "Chính Sách Vận Chuyển"; return View(); }
        public ActionResult ChinhSachDoiTra() { ViewBag.Title = "Chính Sách Đổi Trả"; return View(); }
        public ActionResult ChinhSachKiemHang() { ViewBag.Title = "Chính Sách Kiểm Hàng"; return View(); }
        public ActionResult ChinhSachThanhToan() { ViewBag.Title = "Chính Sách Thanh Toán"; return View(); }
        public ActionResult ChinhSachThuMua() { ViewBag.Title = "Chính Sách Thu Mua Đồ Cũ"; return View(); }
        public ActionResult HuongDanMuaHang() { ViewBag.Title = "Hướng Dẫn Mua Hàng"; return View(); }
        public ActionResult LienHe() { ViewBag.Title = "Liên Hệ"; return View(); }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult LienHe(string hoTen, string email, string sdt, string noiDung, HttpPostedFileBase fileAnh)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    LienHe lh = new LienHe();
                    lh.hoTen = hoTen;
                    lh.email = email;
                    lh.sdt = sdt;
                    lh.noiDung = noiDung;
                    lh.ngayGui = DateTime.Now;
                    lh.trangThai = "Chưa đọc";

                    if (fileAnh != null && fileAnh.ContentLength > 0)
                    {
                        string fileName = "contact-" + DateTime.Now.Ticks + System.IO.Path.GetExtension(fileAnh.FileName);
                        string path = System.IO.Path.Combine(Server.MapPath("~/Images/lienhe/"), fileName);

                        if (!System.IO.Directory.Exists(Server.MapPath("~/Images/lienhe/")))
                        {
                            System.IO.Directory.CreateDirectory(Server.MapPath("~/Images/lienhe/"));
                        }

                        fileAnh.SaveAs(path);
                        lh.hinhAnh = fileName;
                    }

                    db.LienHes.Add(lh);
                    db.SaveChanges();

                    TempData["Success"] = "Cảm ơn bạn đã liên hệ! Chúng tôi sẽ phản hồi sớm nhất.";
                    return RedirectToAction("Contact");
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Gửi tin nhắn thất bại. Lỗi: " + ex.Message;
            }
            return View();
        }

        public ActionResult HeThongCuaHang()
        {
            var danhSachCuaHang = new List<CuaHangViewModel>
            {
                new CuaHangViewModel
                {
                    TenChiNhanh = "Chi nhánh TP.HCM (Trụ sở chính)",
                    DiaChi = "06 Trần Văn Ơn, Phú Hòa, Thủ Dầu Một, Bình Dương",
                    SoDienThoai = "0865 791 728",
                    GioMoCua = "08:00 - 22:00",
                    MapEmbedUrl = "https://www.google.com/maps/embed?pb=!1m18!1m12!1m3!1d3916.753306798634!2d106.6660963147195!3d10.981994992182156!2m3!1f0!2f0!3f0!3m2!1i1024!2i768!4f13.1!3m3!1m2!1s0x3174d115b1f79a3f%3A0x6c6c2a749c3a1b2a!2zVHLGsOG7nW5nIMSQ4bqhaSBo4buNYyBUaOG7pyBE4bqndSBN4buZdA!5e0!3m2!1svi!2s!4v1646728164354!5m2!1svi!2s"
                },
                new CuaHangViewModel
                {
                    TenChiNhanh = "Chi nhánh Hà Nội",
                    DiaChi = "456 Đường Cầu Giấy, Q. Cầu Giấy, Hà Nội",
                    SoDienThoai = "0900 123 456",
                    GioMoCua = "09:00 - 21:00",
                    MapEmbedUrl = "https://www.google.com/maps/embed?pb=!1m18!1m12!1m3!1d3723.926558646663!2d105.79380731533225!3d21.03562438599462!2m3!1f0!2f0!3f0!3m2!1i1024!2i768!4f13.1!3m3!1m2!1s0x3135ab4c60651b37%3A0x6e70667234376072!2zQ8qdHUgR2nhuqV5LCBIw6AgTuG7mWksIFZp4buHdCBOYW0!5e0!3m2!1svi!2s!4v1646728256789!5m2!1svi!2s"
                }
            };

            return View(danhSachCuaHang);
        }

        public ActionResult TinTucSuKien() { ViewBag.Title = "Tin Tức - Sự Kiện"; return View(); }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult LienHe(FormCollection f)
        {
            ViewBag.Title = "Liên Hệ";
            string hoTen = f["hoTen"];
            string email = f["email"];
            string noiDung = f["noiDung"];

            if (string.IsNullOrEmpty(hoTen) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(noiDung))
            {
                ViewBag.Error = "Vui lòng điền đầy đủ thông tin.";
                return View();
            }

            LienHe tinNhanMoi = new LienHe();
            tinNhanMoi.hoTen = hoTen;
            tinNhanMoi.email = email;
            tinNhanMoi.noiDung = noiDung;
            tinNhanMoi.ngayGui = DateTime.Now;
            tinNhanMoi.trangThai = "Chưa đọc";

            db.LienHes.Add(tinNhanMoi);
            db.SaveChanges();

            TempData["SuccessMessage"] = "Gửi liên hệ thành công!";
            return RedirectToAction("LienHe");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
