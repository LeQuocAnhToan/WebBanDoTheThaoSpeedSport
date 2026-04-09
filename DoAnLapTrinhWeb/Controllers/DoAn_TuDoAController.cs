using DoAnLapTrinhWeb.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace DoAnLapTrinhWeb.Controllers
{
    public class TuDoAoController : Controller
    {
        private ShopTheThao_Online1Entities db = new ShopTheThao_Online1Entities();


        public ActionResult Index()
        {
            // Kiểm tra đăng nhập
            if (Session["MaKhachHang"] == null)
            {
                return RedirectToAction("DangNhap", "DoAn_User", new { ReturnUrl = Url.Action("Index", "TuDoAo") });
            }
            int maKH = (int)Session["MaKhachHang"];

            // Lấy danh sách sản phẩm sở hữu của khách
            // Include luôn PhieuThuMuas để biết trạng thái hiện tại
            var listSPSH = db.SanPhamSoHuus
                             .Where(s => s.maKH == maKH)
                             .Include(s => s.ChiTietSanPham.SanPham) // Lấy tên SP
                             .Include(s => s.ChiTietSanPham.SanPham.DanhMuc) // Lấy danh mục để check
                             .Include(s => s.PhieuThuMuas)           // Lấy lịch sử thu mua
                             .OrderByDescending(s => s.ngayMua)
                             .ToList();


            var danhMucChoPhep = new List<int> { 5, 6, 7, 10 };

            // Tính toán giá trị ước tính cho từng món
            foreach (var item in listSPSH)
            {
                int maDM = item.ChiTietSanPham.SanPham.maDM;

                // 1. Nếu KHÔNG thuộc danh mục cho phép -> Chặn luôn
                if (!danhMucChoPhep.Contains(maDM))
                {
                    item.giaTriThuMuaUocTinh = 0;
                    item.choPhepThuMua = false; // (Biến này nằm trong file Metadata)
                }
                else
                {
                    // 2. Nếu được phép -> Tính giá khấu hao
                    double soThangSuDung = (DateTime.Now - item.ngayMua).TotalDays / 30;
                    decimal giaGoc = item.ChiTietSanPham.giaBan;

                    // Công thức: Giảm 10% phí cứng + 5% mỗi tháng
                    double phanTramKhauHao = 0.10 + (soThangSuDung * 0.05);

                    // Nếu cũ quá (mất > 80% giá trị) -> Không thu
                    if (phanTramKhauHao > 0.8)
                    {
                        item.giaTriThuMuaUocTinh = 0;
                        item.choPhepThuMua = false;
                    }
                    else
                    {
                        decimal giaUocTinh = giaGoc * (decimal)(1 - phanTramKhauHao);
                        // Làm tròn đến hàng nghìn
                        item.giaTriThuMuaUocTinh = Math.Round(giaUocTinh / 1000) * 1000;
                        item.choPhepThuMua = true;
                    }
                }
            }

            return View(listSPSH);
        }

  
        [HttpPost]
        public ActionResult GuiYeuCauThuMua(int maSPSH, decimal giaDeNghi, List<HttpPostedFileBase> fileAnhs, List<string> chuThichs)
        {
            try
            {
                if (Session["MaKhachHang"] == null)
                    return Json(new { success = false, msg = "Vui lòng đăng nhập lại!" });

                int maKH = (int)Session["MaKhachHang"];

                var spsh = db.SanPhamSoHuus.Find(maSPSH);
                if (spsh == null) return Json(new { success = false, msg = "Sản phẩm không tồn tại." });

                // Check trạng thái cũ
                var checkPhieu = db.PhieuThuMuas.FirstOrDefault(p => p.maSPSH == maSPSH &&
                                 p.trangThai != "Hủy" && p.trangThai != "Từ chối" && p.trangThai != "Hoàn tất");

                if (checkPhieu != null) return Json(new { success = false, msg = "Sản phẩm đang được định giá." });

                PhieuThuMua ptm = new PhieuThuMua();
                ptm.maSPSH = maSPSH;



                ptm.ngayYeuCau = DateTime.Now;
                ptm.trangThai = "Chờ định giá";
                ptm.giaDeNghiCuaKhach = giaDeNghi;
                ptm.giaDinhGiaCuaShop = 0;

                // --- XỬ LÝ LƯU ẢNH ---
                string listTenAnh = "";

                if (fileAnhs != null && fileAnhs.Count > 0)
                {
                    // Lưu vào thư mục ~/Images/thumua/
                    string folderPath = Server.MapPath("~/Images/thumua/");
                    if (!Directory.Exists(folderPath))
                    {
                        Directory.CreateDirectory(folderPath);
                    }

                    for (int i = 0; i < fileAnhs.Count; i++)
                    {
                        var file = fileAnhs[i];
                        if (file != null && file.ContentLength > 0)
                        {
                            // 1. Lưu file ảnh
                            string ext = Path.GetExtension(file.FileName);
                            string fileName = $"TM_{maSPSH}_{DateTime.Now.Ticks}_{i}{ext}";
                            string path = Path.Combine(folderPath, fileName);
                            file.SaveAs(path);

                            // 2. Lấy chú thích (nếu có)
                            string note = "";
                            if (chuThichs != null && i < chuThichs.Count && !string.IsNullOrEmpty(chuThichs[i]))
                            {
                                // Xóa các ký tự đặc biệt (; và |) để tránh lỗi format
                                note = chuThichs[i].Replace(";", "").Replace("|", "");
                            }

                            // 3. Nối chuỗi theo định dạng: "TênẢnh|ChúThích;"
                            listTenAnh += fileName + "|" + note + ";";
                        }
                    }
                    ptm.hinhAnh = listTenAnh;
                }
                else
                {
                    return Json(new { success = false, msg = "Vui lòng tải lên ít nhất 1 ảnh thực tế!" });
                }

                db.PhieuThuMuas.Add(ptm);

                // Cập nhật giá đề nghị vào sản phẩm sở hữu
                spsh.giaTriThuMuaUocTinh = giaDeNghi;

                db.SaveChanges();

                return Json(new { success = true, msg = "Gửi yêu cầu thành công! Vui lòng chờ Shop thẩm định." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, msg = "Lỗi hệ thống: " + ex.Message });
            }
        }
        public ActionResult XemChiTietYeuCau(int id)
        {
            if (Session["MaKhachHang"] == null) return HttpNotFound();
            int maKH = (int)Session["MaKhachHang"];

            // Lấy phiếu thu mua, đảm bảo đúng là của khách hàng này (Bảo mật)
            // Truy vấn ngược từ SanPhamSoHuu để check maKH
            var phieu = db.PhieuThuMuas
                          .Include(p => p.SanPhamSoHuu.ChiTietSanPham.SanPham)
                          .FirstOrDefault(p => p.maPTM == id && p.SanPhamSoHuu.maKH == maKH);

            if (phieu == null) return HttpNotFound();

            return PartialView("_UserPhieuDetail", phieu);
        }

        [HttpPost]
        public JsonResult HuyYeuCau(int id)
        {
            try
            {
                if (Session["MaKhachHang"] == null)
                    return Json(new { success = false, msg = "Vui lòng đăng nhập!" });

                int maKH = (int)Session["MaKhachHang"];

                var phieu = db.PhieuThuMuas
                              .Include(p => p.SanPhamSoHuu)
                              .FirstOrDefault(p => p.maPTM == id && p.SanPhamSoHuu.maKH == maKH);

                if (phieu == null)
                    return Json(new { success = false, msg = "Không tìm thấy yêu cầu." });

                // Chỉ cho phép hủy khi chưa được xử lý
                if (phieu.trangThai != "Chờ định giá")
                {
                    return Json(new { success = false, msg = "Yêu cầu này đã được Shop xử lý, không thể hủy!" });
                }

                // Xóa phiếu (Vì chưa xử lý nên xóa hẳn luôn để khách gửi lại cái mới nếu muốn)
                db.PhieuThuMuas.Remove(phieu);
                db.SaveChanges();

                return Json(new { success = true, msg = "Đã hủy yêu cầu định giá thành công." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, msg = "Lỗi: " + ex.Message });
            }
        }
        // =========================================================
        // 3. THÊM ĐƠN HÀNG CŨ (CLAIM ORDER) - MỚI THÊM
        // =========================================================
        [HttpPost]
        public ActionResult ThemDonHangCu(int maDonHang, string sdtNhanHang)
        {
            try
            {
                if (Session["MaKhachHang"] == null)
                    return Json(new { success = false, msg = "Vui lòng đăng nhập!" });

                int maKH = (int)Session["MaKhachHang"];

                // 1. Tìm đơn hàng khớp Mã + SĐT
                var donHang = db.DonHangs
                                .Include(d => d.ChiTietDonHangs)
                                .FirstOrDefault(d => d.maDH == maDonHang && d.sdtNhanHang == sdtNhanHang);

                if (donHang == null)
                {
                    return Json(new { success = false, msg = "Không tìm thấy đơn hàng hoặc SĐT không khớp!" });
                }

                // Chỉ cho phép thêm đơn đã giao xong
                if (donHang.trangThai != "Đã giao" && donHang.trangThai != "Hoàn tất")
                {
                    return Json(new { success = false, msg = "Đơn hàng chưa hoàn tất, không thể thêm vào tủ đồ." });
                }

                // 2. Thêm sản phẩm vào tủ đồ
                int countAdded = 0;
                foreach (var chiTiet in donHang.ChiTietDonHangs)
                {
                    // Kiểm tra trùng (đã có trong tủ đồ chưa)
                    bool isExist = db.SanPhamSoHuus.Any(s => s.maKH == maKH && s.maCTSP == chiTiet.maCTSP && s.maCTDH == donHang.maDH);

                    if (!isExist)
                    {
                        for (int i = 0; i < chiTiet.soLuong; i++)
                        {
                            SanPhamSoHuu sp = new SanPhamSoHuu();
                            sp.maKH = maKH;
                            sp.maCTSP = chiTiet.maCTSP;
                            sp.maCTDH = donHang.maDH; // Đánh dấu nguồn gốc
                            sp.ngayMua = donHang.ngayDat ?? DateTime.Now;
                            sp.ngayHetHanBaoHanh = sp.ngayMua.AddYears(1);
                            sp.giaTriThuMuaUocTinh = 0;

                            db.SanPhamSoHuus.Add(sp);
                            countAdded++;
                        }
                    }
                }

                if (countAdded > 0)
                {
                    db.SaveChanges();
                    return Json(new { success = true, msg = $"Đã thêm thành công {countAdded} sản phẩm vào tủ đồ!" });
                }
                else
                {
                    return Json(new { success = false, msg = "Đơn hàng này đã có trong tủ đồ của bạn rồi." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, msg = "Lỗi: " + ex.Message });
            }
        }
        [HttpPost]
        public JsonResult XoaKhoiTuDo(int id)
        {
            try
            {
                if (Session["MaKhachHang"] == null)
                    return Json(new { success = false, msg = "Vui lòng đăng nhập!" });

                int maKH = (int)Session["MaKhachHang"];

                // Tìm sản phẩm và đảm bảo nó thuộc về khách hàng đang đăng nhập
                var item = db.SanPhamSoHuus
                             .Include(s => s.PhieuThuMuas)
                             .FirstOrDefault(s => s.maSPSH == id && s.maKH == maKH);

                if (item == null)
                    return Json(new { success = false, msg = "Không tìm thấy sản phẩm." });

                // CHECK: Nếu đang có phiếu thu mua đang xử lý -> Không cho xóa
                var phieuDangXuLy = item.PhieuThuMuas.Any(p => p.trangThai == "Chờ định giá" || p.trangThai == "Đã định giá");
                if (phieuDangXuLy)
                {
                    return Json(new { success = false, msg = "Sản phẩm này đang được Shop định giá, không thể xóa lúc này!" });
                }

                // Xóa các phiếu thu mua cũ (Lịch sử) liên quan trước để tránh lỗi khóa ngoại
                // (Nếu DB em có Cascade Delete thì không cần dòng này, nhưng viết cho chắc)
                db.PhieuThuMuas.RemoveRange(item.PhieuThuMuas);

                // Xóa sản phẩm sở hữu
                db.SanPhamSoHuus.Remove(item);
                db.SaveChanges();

                return Json(new { success = true, msg = "Đã xóa sản phẩm khỏi tủ đồ." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, msg = "Lỗi: " + ex.Message });
            }
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}