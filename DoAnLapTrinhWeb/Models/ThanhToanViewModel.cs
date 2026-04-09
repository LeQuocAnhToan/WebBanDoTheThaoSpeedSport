using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel.DataAnnotations;

namespace DoAnLapTrinhWeb.Models
{
    public class ThanhToanViewModel
    {
        // 1. Thông tin Khách hàng (để điền vào form)
        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [Display(Name = "Họ và tên người nhận")]
        public string HoTen { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [Display(Name = "Số điện thoại")]
        public string SoDienThoai { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ")]
        [Display(Name = "Địa chỉ giao hàng")]
        public string DiaChi { get; set; }

        [Display(Name = "Ghi chú (tùy chọn)")]
        public string GhiChu { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn phương thức thanh toán")]
        public string PhuongThucThanhToan { get; set; }

        // 2. Thông tin Giỏ hàng (để hiển thị tóm tắt)
        public List<GioHangItem> CartItems { get; set; }
        public decimal TongTienHang { get; set; }
        public decimal TienTinDung { get; set; }
        public decimal TongPhaiTra { get; set; }

        public ThanhToanViewModel()
        {
            // Khởi tạo list để tránh lỗi null
            CartItems = new List<GioHangItem>();
        }
    }
}