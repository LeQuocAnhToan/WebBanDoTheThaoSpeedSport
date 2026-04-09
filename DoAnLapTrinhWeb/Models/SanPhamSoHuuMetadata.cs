using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema; // Cần thư viện này để dùng [NotMapped]
using System.Linq;
using System.Web;

namespace DoAnLapTrinhWeb.Models // <--- QUAN TRỌNG: Phải giống hệt namespace của file gốc
{
    // Từ khóa 'partial' giúp nối file này vào file gốc
    public partial class SanPhamSoHuu
    {
        // [NotMapped]: Nghĩa là biến này chỉ dùng tính toán, không lưu vào Database
        [NotMapped]
        public bool choPhepThuMua { get; set; } = true;

        [NotMapped]
        public decimal giaMuaGoc
        {
            get
            {
                // Kiểm tra null để tránh lỗi crash
                if (this.ChiTietSanPham != null)
                {
                    return this.ChiTietSanPham.giaBan;
                }
                return 0;
            }
        }

        [NotMapped]
        public string tenDanhMuc
        {
            get
            {
                // Dùng toán tử ?. để kiểm tra từng cấp (nếu null thì trả về "Khác")
                return this.ChiTietSanPham?.SanPham?.DanhMuc?.tenDM ?? "Khác";
            }
        }
    }
}