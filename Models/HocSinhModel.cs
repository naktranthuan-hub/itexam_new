using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;
using TracNghiemHocSinh.dbTracNghiem;

namespace TracNghiemHocSinh.Models
{
    public class HocSinhModel
    {
        public int Id;
        [DisplayName("Số thứ tự")]
        public int STTTrongLop { get; set; }
        [DisplayName("Lớp")]
        public string Lop { get; set; }
        [DisplayName("Họ và tên")]
        public string HoTen { get; set; }

        public string MaTruong;
        [DisplayName("Tên trường")]

        public string TenTruong { get; set; }
        public bool DoiMatKhau;
        public string RoleType;
        [DisplayName("Mật khẩu")]
        [DataType(DataType.Password)]
        public string MatKhau { get; set; }

        public string Email;
    }
}