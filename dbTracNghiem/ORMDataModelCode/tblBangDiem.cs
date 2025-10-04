using DevExpress.Xpo;
namespace TracNghiemHocSinh.dbTracNghiem
{

    public partial class tblBangDiem
    {
        public tblBangDiem(Session session) : base(session) { }
        public override void AfterConstruction() { base.AfterConstruction(); }
    }

}
