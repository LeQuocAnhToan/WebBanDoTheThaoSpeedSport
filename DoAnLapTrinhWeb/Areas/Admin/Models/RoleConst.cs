using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace DoAnLapTrinhWeb.Models
{
    // Class lưu các hằng số Quyền hạn để dùng chung toàn dự án
    public static class RoleConst
    {
        public const int Admin = 7;      // Quản trị viên (Quyền to nhất)
        public const int QuanLy = 1;     // Quản lý cửa hàng
        public const int KyThuat = 3;    // Nhân viên kỹ thuật (Thu mua/Bảo hành)
        public const int BanHang = 5;    // Nhân viên bán hàng (Đơn hàng/Thanh toán)
        public const int KhachHang = 6;  // Khách hàng
    }
}