using System.Collections.Generic;
using TracNghiemHocSinh.Controllers;

namespace TracNghiemHocSinh.Models
{
    public class chiTietDaChamDiem
    {
        public chiTietDaChamDiem()
        {
            noiDungDaChamDiems = new List<noiDungDaChamDiem>();
        }
        public chiTietDaChamDiem(double _diem, List<noiDungDaChamDiem> _noiDungDaChamDiem)
        {
            noiDungDaChamDiems = new List<noiDungDaChamDiem>();
            noiDungDaChamDiems = _noiDungDaChamDiem;
            diem = _diem;
        }
        public chiTietDaChamDiem(double _diem, List<noiDungDaChamDiem> _noiDungDaChamDiem, bool _hienThiDiem)
        {
            noiDungDaChamDiems = new List<noiDungDaChamDiem>();
            noiDungDaChamDiems = _noiDungDaChamDiem;
            diem = _diem;
            hienThiDiem = _hienThiDiem;
        }
        public double diem { get; set; }
        public List<noiDungDaChamDiem> noiDungDaChamDiems { get; set; }
        public bool hienThiDiem { get; set; } = false;
    }
    public class noiDungDaChamDiem
    {
        public bool dung_sai { get; set; }
        public string dapAn { get; set; }
        public int CauHoiId { get; set; }
        public int quizType { get; set; }
        public double diem { get; set; }
        public bool chuaTraLoi { get; set; } = false;
    }
    public class ThongTinKyKTv2
    {
        public int TongSoCauHoi { get; set; }
        public int ThoiGianLamBai { get; set; }
        public int MaBangDiem { get; set; }
    }
    public class chiTietBangDiem
    {
        public chiTiet chiTiet { get; set; }

        public CauHoiViewModel cauHoi { get; set; }
    }
    public class chiTietBangDiemModel
    {
        public int MaBangDiem { get; set; }
        public int MaCauHoi { get; set; }
        public short quizType { get; set; }
        public string DapAnTrongCauHoi_bak { get; set; }
        public string DapAnHocSinhChon { get; set; }
        public bool HoanThanh { get; set; }
        public int MaKyKT { get; set; }
        public string NhanXetCuaGV { get; set; }
    }
    public class chiTietBangDiems
    {
        public List<chiTiet> chiTiets { get; set; }
        public List<CauHoiViewModel> cauHois { get; set; }
    }
    public class chiTiet
    {
        public int Id { get; set; }
        public string DapAnHocSinhChon { get; set; }
        public int CauHoiId { get; set; }
        public int quizType { get; set; }
    }
    public class cauHoi
    {
        public string NoiDung { get; set; }
        public string NoiDungPicPath { get; set; }
        public short quizType { get; set; }
        public string TraLoi1 { get; set; }
        public string TraLoi2 { get; set; }
        public string TraLoi3 { get; set; }
        public string TraLoi4 { get; set; }
        public string TraLoi5 { get; set; }
        public string TraLoi6 { get; set; }
        public string TraLoi7 { get; set; }
        public string TraLoi8 { get; set; }
        public int CauHoiId { get; internal set; }
        public int chiTietBangDiemId { get; internal set; }
    }
    public class BangDiemInfo
    {
        public int ThoiGianConLai { get; set; }
        public int MaBangDiem { get; set; }
    }
}