using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using DoAnLapTrinhWeb.Models; // Để sử dụng RoleConst

namespace DoAnLapTrinhWeb.Filters
{
    public class PhanQuyenKiemTra : ActionFilterAttribute
    {
        // Danh sách quyền được phép truy cập (Truyền từ Controller sang)
        public int[] MaQuyen { get; set; }

        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            // 1. CHECK ĐĂNG NHẬP
            // Lưu ý: Kiểm tra xem bên Controller Đăng Nhập em lưu là "MaPQ" hay "MaQuyen" nhé
            var sessionQuyen = HttpContext.Current.Session["MaPQ"];

            if (sessionQuyen == null)
            {
                // Chưa đăng nhập -> Đá về trang Login Admin
                filterContext.Result = new RedirectResult("~/Admin/Account/Login");
                return;
            }

            int quyenHienTai = int.Parse(sessionQuyen.ToString());

            // 2. CHECK ADMIN TỐI CAO (7) -> "Thẻ bài miễn tử"
            // Admin được quyền truy cập mọi nơi, không cần kiểm tra gì thêm
            if (quyenHienTai == RoleConst.Admin)
            {
                return;
            }

            // 3. CHECK KHÁCH HÀNG (6) -> Chặn tuyệt đối
            // Khách hàng không bao giờ được lảng vảng vào trang Admin
            if (quyenHienTai == RoleConst.KhachHang)
            {
                filterContext.Result = new RedirectResult("~/"); // Đá về trang chủ bán hàng
                return;
            }

            // 4. CHECK QUYỀN CỤ THỂ (Dành cho Nhân viên: 1, 3, 5)
            // Nếu Controller có yêu cầu danh sách quyền cụ thể (MaQuyen không rỗng)
            if (MaQuyen != null && MaQuyen.Length > 0)
            {
                // Nếu quyền hiện tại KHÔNG nằm trong danh sách cho phép
                if (!MaQuyen.Contains(quyenHienTai))
                {
                    // Đá về trang báo lỗi "Bạn không có quyền truy cập"
                    // (Em nhớ tạo View này nhé, hoặc đá về trang Dashboard cũng được)
                    filterContext.Result = new RedirectResult("~/Admin/AdminDashboard/LoiPhanQuyen");
                }
            }

            // 5. MẶC ĐỊNH
            // Nếu MaQuyen để trống (null), nghĩa là trang này là "Sân chơi chung" cho nội bộ.
            // Vì Khách hàng (6) đã bị chặn ở bước 3, nên xuống đến đây an toàn.
        }
    }
}