using DevExpress.Xpo;
namespace TracNghiemHocSinh.dbTracNghiem
{

    public partial class tblPasscode
    {
        public tblPasscode(Session session) : base(session) { }
        public override void AfterConstruction() { base.AfterConstruction(); }
    }

}
