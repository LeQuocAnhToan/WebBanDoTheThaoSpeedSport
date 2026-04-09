using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace DoAnLapTrinhWeb.Models
{
    public class NavMenuViewModel
    {
        public DanhMuc DanhMucCha { get; set; }
        public List<ThuongHieu> CacHangCon { get; set; }

        public NavMenuViewModel()
        {
            CacHangCon = new List<ThuongHieu>();
        }
    }
}