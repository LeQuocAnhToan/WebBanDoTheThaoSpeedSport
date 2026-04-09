using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace DoAnLapTrinhWeb.Models
{
    public class GioHangItem
    {
        public int MaChiTietSP { get; set; } // ID của Size/Màu
        public int MaSanPham { get; set; }   // ID của sản phẩm "Cha"
        public string TenSanPham { get; set; }
        public string HinhAnh { get; set; }
        public string Size { get; set; }
        public string MauSac { get; set; }
        public decimal DonGia { get; set; }
        public int SoLuong { get; set; }

        // Hàm tính thành tiền
        public decimal ThanhTien
        {
            get { return SoLuong * DonGia; }
        }
    }
}