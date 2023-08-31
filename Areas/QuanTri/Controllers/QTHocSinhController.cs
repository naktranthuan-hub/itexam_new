using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.OleDb;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using DevExpress.Spreadsheet;
using DevExpress.Spreadsheet.Export;
using DevExpress.Xpo;
using TracNghiemHocSinh.dbTracNghiem;

namespace TracNghiemHocSinh.Areas.QuanTri.Controllers
{
    [CustomAuth("gv", "totruong")]
    public class QTHocSinhController : Controller
    {
        UnitOfWork _uow = new UnitOfWork();
        protected override void Dispose(bool disposing)
        {
            if(disposing)
                _uow.Dispose();
            base.Dispose(disposing);
        }
        // GET: QuanTri/QTHocSinh
        
        public ActionResult Index()
        {
            return View();
        }
        public ActionResult ImportHocSinh()
        {
            return View();
        }
        public ActionResult LoadFileExcel()
        {
            return PartialView("_loadFileExcel");
        }
        [HttpPost]
        public ActionResult LoadFileExcel(string matruong)
        {
            HttpPostedFileBase file = null;
            List<LoadFileExcelModel> tblHocSinhs = new List<LoadFileExcelModel>();

            if (Request.Files["file"] != null)
            {
                file = Request.Files["file"];
                Workbook wb = new Workbook();
                wb.LoadDocument(file.InputStream, DocumentFormat.Xlsx);
                RangeDataSourceOptions options = new RangeDataSourceOptions();
                options.UseFirstRowAsHeader = true;
                options.SkipHiddenColumns = true; options.SkipHiddenRows = true;
                //Kiểm tra tồn tại của bảng Data trong file
                bool wbTonTai = false, tableTonTai = false; int tblIndex = -1;
                string sheetName = "DsHocSinh"; string tblName = "Data";
                foreach (var sheet in wb.Worksheets)
                {
                    if (sheet.Name == sheetName) wbTonTai = true;
                }
                if (wbTonTai)
                {
                    for (int i = 0; i < wb.Worksheets[sheetName].Tables.Count; i++)
                    {
                        if (wb.Worksheets[sheetName].Tables[i].Name == tblName) { tableTonTai = true; tblIndex = i; }

                    }
                }
                if (tableTonTai)
                {
                    var tbl = wb.Worksheets[sheetName].Tables[tblIndex];
                    dataTable = wb.Worksheets[sheetName].CreateDataTable(tbl.Range,true,true);
                    dataTable.Columns["STTTrongLop"].DataType = typeof(int);
                    DataTableExporter exporter = wb.Worksheets[sheetName].CreateDataTableExporter(tbl.Range, dataTable, true);
                    exporter.Export();
                    tblHocSinhs = dataTable.AsEnumerable().Select(x=>new LoadFileExcelModel {
                        Lop = dataTable.Columns.Contains("Lop") ? x.ItemArray[x.Table.Columns["Lop"].Ordinal].ToString() : DBNull.Value.ToString(),
                        HoTen = dataTable.Columns.Contains("HoTen") ? x.ItemArray[x.Table.Columns["HoTen"].Ordinal].ToString() : DBNull.Value.ToString(),
                        STTTrongLop = dataTable.Columns.Contains("STTTrongLop") ? x.ItemArray[x.Table.Columns["STTTrongLop"].Ordinal].ToInt16() : -1,
                        Email = "hs@gmail.com",
                        MatKhau = "1"
                    }).ToList();
                    DataColumn col = new DataColumn()
                    {
                        ColumnName = "MaTruong",
                        DefaultValue = matruong,
                    };
                    dataTable.Columns.Add(col);
                    col = new DataColumn()
                    {
                        ColumnName = "MatKhau",
                        DefaultValue = "1"
                    };
                    dataTable.Columns.Add(col);
                }
            }
            return PartialView("_loadFileExcel", tblHocSinhs);
        }
        
        static DataTable dataTable;
        public JsonResult LuuDuLieu()
        {
            string strConn= ConfigurationManager.ConnectionStrings["dbConnect"].ToString();
            string result=dataTable.SaveLargeDataToSQLServer("tblHocSinh",strConn);
            if(result=="OK")
                return Json(result,JsonRequestBehavior.AllowGet);
            else
                return Json(new Exception(result),JsonRequestBehavior.AllowGet);
        }
        public ActionResult DownloadFile()
        {
            string filePath = "/App_Data/HocSinh.xlsx";
            string fullName = Server.MapPath("~" + filePath);

            byte[] fileBytes = GetFile(fullName);
            return File(
                fileBytes, System.Net.Mime.MediaTypeNames.Application.Octet, "HocSinh.xlsx");
        }

        byte[] GetFile(string s)
        {
            byte[] data;
            using (System.IO.FileStream fs = System.IO.File.OpenRead(s))
            {
                data = new byte[fs.Length];
                int br = fs.Read(data, 0, data.Length);
                if (br != fs.Length)
                    throw new System.IO.IOException(s);
                fs.Close();
            }
            return data;
        }
        public ActionResult XuLyLoiDSKyKT()
        {
            return View();
        }

    }
}
namespace TracNghiemHocSinh
{
    public class LoadFileExcelModel
    {
        public int Id { get; set; }
        public string HoTen { get; set; }
        public int STTTrongLop { get; set; }
        public string Lop { get; set; }
        public string MatKhau { get; set; }
        public string Email { get; set; }
    }
}
#region
//[HttpPost]
//public ActionResult LoadFileExcel(string matruong)
//{
//    HttpPostedFileBase file = null;
//    List<LoadFileExcelModel> tblHocSinhs = new List<LoadFileExcelModel>();

//    if (Request.Files["file"] != null)
//    {
//        file = Request.Files["file"];
//        //tblHocSinhs = _uow.Query<tblHocSinh>().Select(x => new LoadFileExcelModel { Id = x.Id, HoTen = x.HoTen, STTTrongLop = x.STTTrongLop, Lop = x.Lop, MatKhau = x.MatKhau, Email = x.Email }).ToList();

//        DataSet ds = new DataSet();

//        string fileExtension = System.IO.Path.GetExtension(Request.Files["file"].FileName);
//        if (fileExtension == ".xls" || fileExtension == ".xlsx")
//        {
//            string fileLocation = Server.MapPath("~/temp/") + Request.Files["file"].FileName;
//            if (System.IO.File.Exists(fileLocation))
//            {
//                System.IO.File.Delete(fileLocation);
//            }
//            file.SaveAs(fileLocation);
//            string excelConnectionString = string.Empty;
//            excelConnectionString = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + fileLocation + ";Extended Properties=\"Excel 12.0;HDR=Yes;IMEX=2\"";
//            //connection String for xls file format.  
//            if (fileExtension == ".xls")
//            {
//                excelConnectionString = "Provider=Microsoft.Jet.OLEDB.4.0;Data Source=" + fileLocation + ";Extended Properties=\"Excel 8.0;HDR=Yes;IMEX=2\"";
//            }
//            //connection String for xlsx file format.  
//            else if (fileExtension == ".xlsx")
//            {
//                excelConnectionString = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + fileLocation + ";Extended Properties=\"Excel 12.0;HDR=Yes;IMEX=2\"";
//            }
//            //Create Connection to Excel work book and add oledb namespace  
//            using (OleDbConnection excelConnection = new OleDbConnection(excelConnectionString))
//            {
//                try
//                {
//                    excelConnection.Open();
//                }
//                catch (Exception ex)
//                {
//                    ViewBag.ErrorMessage = ex.Message;
//                }
//                DataTable dt = new DataTable();

//                dt = excelConnection.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, null);
//                if (dt == null)
//                {
//                    return null;
//                }
//                String[] excelSheets = new String[dt.Rows.Count];
//                int t = 0;
//                //excel data saves in temp file here.  
//                foreach (DataRow row in dt.Rows)
//                {
//                    excelSheets[t] = row["TABLE_NAME"].ToString();
//                    t++;
//                }

//                using (OleDbConnection excelConnection1 = new OleDbConnection(excelConnectionString))
//                {

//                    string query = string.Format("Select * from [{0}]", excelSheets[0]);
//                    using (OleDbDataAdapter dataAdapter = new OleDbDataAdapter(query, excelConnection1))
//                    {
//                        dataTable = new DataTable();
//                        dataAdapter.Fill(ds);
//                        DataColumnCollection columns = ds.Tables[0].Columns;
//                        tblHocSinhs = ds.Tables[0].AsEnumerable().Select(x => new LoadFileExcelModel
//                        {
//                            Lop = columns.Contains("Lop") ? x.ItemArray[x.Table.Columns["Lop"].Ordinal].ToString() : DBNull.Value.ToString(),
//                            HoTen = columns.Contains("HoTen") ? x.ItemArray[x.Table.Columns["HoTen"].Ordinal].ToString() : DBNull.Value.ToString(),
//                            STTTrongLop = columns.Contains("STTTrongLop") ? x.ItemArray[x.Table.Columns["STTTrongLop"].Ordinal].ToInt16() : -1,
//                            Email = columns.Contains("Email") ? x.ItemArray[x.Table.Columns["Email"].Ordinal].ToString() : "hs@gmail.com",
//                            MatKhau = columns.Contains("MatKhau") ? x.ItemArray[x.Table.Columns["MatKhau"].Ordinal].ToString() : "1"
//                        }).ToList();
//                        DataColumn col = new DataColumn()
//                        {
//                            ColumnName = "MaTruong",
//                            DefaultValue = matruong,
//                        };
//                        ds.Tables[0].Columns.Add(col);
//                        col = new DataColumn()
//                        {
//                            ColumnName = "MatKhau",
//                            DefaultValue = "1"
//                        };
//                        ds.Tables[0].Columns.Add(col);
//                        dataTable = ds.Tables[0];
//                    }
//                }
//            }
//        }
//    }
//    return PartialView("_loadFileExcel", tblHocSinhs);
//}
#endregion