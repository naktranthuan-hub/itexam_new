using DevExpress.Xpo;
namespace TracNghiemHocSinh.dbTracNghiem
{

    public partial class tblBaiHoc
    {
        public tblBaiHoc(Session session) : base(session) { }
        public override void AfterConstruction() { base.AfterConstruction(); }
    }

}
