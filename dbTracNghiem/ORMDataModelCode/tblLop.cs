using DevExpress.Xpo;
namespace TracNghiemHocSinh.dbTracNghiem
{

    public partial class tblLop
    {
        public tblLop(Session session) : base(session) { }
        public override void AfterConstruction() { base.AfterConstruction(); }
    }

}
