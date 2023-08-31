using System.Web;
using System.Web.Mvc;

namespace TracNghiemHocSinh {
    public class FilterConfig {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters) {
            filters.Add(new HandleErrorAttribute());
        }
    }
}
