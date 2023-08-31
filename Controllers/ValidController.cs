using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Xml.Linq;

namespace TracNghiemHocSinh.Controllers
{
    public class ValidController : Controller
    {
        // GET: Valid
        [HttpPost]
        public JsonResult CheckEmail(string email)
        {
            bool status = false;

            string pattern = @"\A(?:[a-z0-9!#$%&'*+/=?^_`{|}~-]+(?:\.[a-z0-9!#$%&'*+/=?^_`{|}~-]+)*@(?:[a-z0-9](?:[a-z0-9-]*[a-z0-9])?\.)+[a-z0-9](?:[a-z0-9-]*[a-z0-9])?)\Z";

            try
            {
                System.Text.RegularExpressions.Regex regex = new System.Text.RegularExpressions.Regex(pattern);
                System.Text.RegularExpressions.Match match = regex.Match(email);
                if (match.Success)
                {
                    status = true;
                }
            }
            catch
            {
                return Json(false);
            }

            return Json(status);
        }
        [HttpPost]
        public JsonResult CheckSubject(string subject)
        {
            bool status = false;
            if (subject.Length > 8) { status=true; }
            return Json(status);
        }
    }
    public class EmailInfo
    {
        [DataType(DataType.EmailAddress)]
        [Display(Name = "Nhập địa chỉ email")]
        [Required(ErrorMessage = "Không được bỏ trống địa chỉ email")]
        //[Remote("CheckEmail", "Valid", HttpMethod = "POST", ErrorMessage = "Địa chỉ email không hợp lệ.")]
        public string email { get; set; }

        [Required]
        //[Remote("CheckSubject", "Valid", HttpMethod = "POST", ErrorMessage = "Nội dung không phù hợp.")]
        public string subject { get; set; }

        [Required]
        public string message { get; set; }
        [Required]
        public string name { get; set; }
        [Required]
        public string ps { get; set; }
        [Required]
        public string eps { get; set; }
        public bool? sendOK { get; set; }

    }
}
