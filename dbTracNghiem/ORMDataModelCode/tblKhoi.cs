using DevExpress.Xpo;
namespace TracNghiemHocSinh.dbTracNghiem
{

    public partial class tblKhoi
    {
        public tblKhoi(Session session) : base(session) { }
        public override void AfterConstruction() { base.AfterConstruction(); }
    }

}
