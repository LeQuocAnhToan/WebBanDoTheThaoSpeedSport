using PagedList;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using DoAnLapTrinhWeb.Models;
using System.Data.Entity;

namespace DoAnLapTrinhWeb.Models
{
    public class SanPhamFilterViewModel
    {
        // 1. Danh sách sản phẩm (ĐÃ ĐƯỢC LỌC)
        public IPagedList<SanPham> SanPhams { get; set; }

        // 2. Danh sách để TẠO BỘ LỌC
        public List<ThuongHieu> TatCaThuongHieus { get; set; }
        public List<string> TatCaMauSacs { get; set; }
        // (Chúng ta sẽ làm giá sau)

        // 3. Danh sách để "NHỚ" người dùng đã chọn gì
        public List<int> SelectedThuongHieus { get; set; }
        public List<string> SelectedMauSacs { get; set; }

        public List<string> SelectedPriceRanges { get; set; }

        public string CurrentSort { get; set; }

        // Hàm khởi tạo (để tránh lỗi Null)
        public SanPhamFilterViewModel()
        {
            TatCaThuongHieus = new List<ThuongHieu>();
            TatCaMauSacs = new List<string>();
            SelectedThuongHieus = new List<int>();
            SelectedMauSacs = new List<string>();
            SelectedPriceRanges = new List<string>();
        }
    }
}