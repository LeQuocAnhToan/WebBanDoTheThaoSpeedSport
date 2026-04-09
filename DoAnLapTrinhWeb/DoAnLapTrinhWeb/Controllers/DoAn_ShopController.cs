using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using DoAnLapTrinhWeb.Models;

namespace DoAnLapTrinhWeb.Controllers
{
    public class DoAn_ShopController : Controller
    {
        Shopthethao_OnlineEntities data = new Shopthethao_OnlineEntities();
        // GET: DoAn_Shop
        public ActionResult Index()
        {
            return View();
        }
        
        public ActionResult NavPartial()
        {
            return View();
        }

        public ActionResult SliderPartial()
        {
            return View();
        }

        public ActionResult DanhMucPartial()
        {
            return View();
        }

        public ActionResult DichVuDacBiet()
        {
            return View();
        }

        public ActionResult SanPhamHotPartial()
        {
            // Lấy dữ liệu sản phẩm từ database thay vì tạo dữ liệu giả
            // Ví dụ: Lấy 3 sản phẩm đầu tiên trong bảng SANPHAM
            var sanPhams = data.SANPHAMs.Take(10).ToList();

            // Nếu muốn lấy sản phẩm mới nhất, có thể sắp xếp theo ngày tạo (nếu có)
            // var sanPhams = data.SANPHAMs.OrderByDescending(s => s.NgayTao).Take(3).ToList();

            return PartialView(sanPhams);
        }
        public ActionResult FooterPartial()
        {
            return View();
        }

    }
}