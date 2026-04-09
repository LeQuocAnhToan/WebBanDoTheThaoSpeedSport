using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace DoAnLapTrinhWeb.Models
{
    public class BaoHanhViewModel
    {
        public int MaSPSH { get; set; }          // Mã sản phẩm sở hữu
        public string TenSanPham { get; set; }
        public string HinhAnh { get; set; }
        public string KichCo { get; set; }
        public string MauSac { get; set; }
        public DateTime NgayMua { get; set; }
        public DateTime? NgayHetHan { get; set; }

        // Trạng thái bảo hành hiện tại (nếu đã gửi phiếu)
        public string TrangThaiPhieu { get; set; }

        // Logic kiểm tra (Chỉ đọc)

        public string LyDoTuChoi { get; set; }
        public bool ConHanBaoHanh
        {
            get
            {
                // Nếu có ngày hết hạn VÀ ngày đó chưa qua -> Còn hạn
                return NgayHetHan.HasValue && NgayHetHan.Value.Date >= DateTime.Now.Date;
            }
        }
    }
}