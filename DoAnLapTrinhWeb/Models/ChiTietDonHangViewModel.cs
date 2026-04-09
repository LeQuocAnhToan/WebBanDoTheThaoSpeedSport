using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace DoAnLapTrinhWeb.Models
{
    public class ChiTietDonHangViewModel
    {
        // 1. Thông tin Đơn Hàng "Cha"
        public DonHang DonHang { get; set; }

        // 2. Danh sách sản phẩm "Con" (đã được join)
        public IEnumerable<ChiTietSanPhamViewModel> SanPhamsTrongDon { get; set; }

        // (ViewModel lồng: dùng lại ViewModel cũ để chứa thông tin sản phẩm)
        public class ChiTietSanPhamViewModel
        {
            public int maSP { get; set; }
            public int maCTSP { get; set; }
            public string tenSP { get; set; }
            public string hinhAnhCT { get; set; }
            public string kichCo { get; set; }
            public string mauSac { get; set; }
            public int soLuong { get; set; }
            public decimal donGiaTaiThoiDiemMua { get; set; }
        }
    }
}