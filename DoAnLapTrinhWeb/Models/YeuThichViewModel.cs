using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace DoAnLapTrinhWeb.Models
{
    public class YeuThichViewModel
    {
        public int MaChiTietSP { get; set; } 
        public int MaSanPham { get; set; }  
        public string TenSanPham { get; set; }
        public string HinhAnh { get; set; }
        public decimal DonGia { get; set; }
        public string Size { get; set; }
        public string MauSac { get; set; }

        public decimal GiaBan => DonGia;
        public int MaSanPhamCha => MaSanPham;
    }
}