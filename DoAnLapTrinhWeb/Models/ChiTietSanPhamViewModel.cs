using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace DoAnLapTrinhWeb.Models
{
    public class ChiTietSanPhamViewModel
    {
        // 1. Thông tin sản phẩm "Cha" (Tên, Mô tả, Thương hiệu...)
        public SanPham SanPhamCha { get; set; }

        // 2. Danh sách TẤT CẢ các biến thể "Con" (Size, Màu, Giá, Tồn kho...)
        public IEnumerable<ChiTietSanPham> BienTheCon { get; set; }

        // 3. (Tùy chọn) Lấy danh sách Size/Màu duy nhất để làm bộ lọc
        public IEnumerable<string> CacSize { get; set; }
        public IEnumerable<string> CacMauSac { get; set; }
        public IEnumerable<SanPham> SanPhamTuongTu { get; set; }
    }
}