using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace DoAnLapTrinhWeb.Models
{
    public class CuaHangViewModel
    {
        public string TenChiNhanh { get; set; }
        public string DiaChi { get; set; }
        public string SoDienThoai { get; set; }
        public string GioMoCua { get; set; }
        public string MapEmbedUrl { get; set; } // Link nhúng Google Maps
    }
}