using DevExpress.Xpo;
namespace TracNghiemHocSinh.dbTracNghiem
{

    public partial class tblHocSinh
    {
        public tblHocSinh(Session session) : base(session) { }
        public override void AfterConstruction() { base.AfterConstruction(); }
    }

}
