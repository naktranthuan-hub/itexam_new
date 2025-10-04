using DevExpress.Data.Extensions;
using DevExpress.Drawing;
using DevExpress.Spreadsheet.Charts;
using DevExpress.Xpo;
using DevExpress.Xpo.DB;
using DevExpress.XtraPrinting;
using DevExpress.XtraRichEdit;
using HtmlAgilityPack;
using Microsoft.Ajax.Utilities;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.Serialization.Formatters.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Hosting;
using System.Xml;
using TracNghiemHocSinh.Controllers;
using TracNghiemHocSinh.dbTracNghiem;
using TracNghiemHocSinh.Models;

namespace TracNghiemHocSinh
{
    /// <summary>
    /// Đoạn văn trong file word
    /// </summary>
    public class Doan
    {
        public string text;
        public bool isAnswer;
    }
    public enum QuestionType
    {
        MotLuaChon = 1,
        NhieuLuaChon = 2,
        GhepNoi = 3,
        SapXep = 4,
        TuLuan = 5,
        DragWord = 6,
        TrueFalse = 7,
    }
    public enum FileType
    {
        [Description(".docx")]
        Word = 1,
        [Description(".xlsx")]
        Excel = 2,
        [Description(".pptx")]
        PowerPoint = 3,
        [Description("Link")]
        Video = 4,
        [Description("shortAnswer")]
        ShortAnswer = 5,
    }
    public enum ObjectType
    {
        HocSinh = 1,
        CauHoi = 2,
    }
    public enum EncryptionResult
    {
        Success = 0,
        Error = 1,
        NotFound = 2,
        NotMatch = 3,
    }
    public enum DataFound
    {
        NotFound = 0,
        Found = 1,
        Error = 2,
    }
    public static class LoadXML
    {
        public static string GetConfigValue(string nameOfNode,bool withDecrypted=false)
        {
            var filePath = HostingEnvironment.MapPath("~/Config/config.xml");

            var xmlDoc = new XmlDocument();
            xmlDoc.Load(filePath);
            var namHocNode = xmlDoc.SelectSingleNode($"//{nameOfNode}");
            if (namHocNode == null) return null;
            if (withDecrypted) return namHocNode.InnerText.Trim().Decrypt();
            return namHocNode.InnerText;
        }
    }
    public static class LoadQuestion
    {
        public static List<tblCauHoi> FromFile(HttpPostedFileBase file, FileType fileType = FileType.Word)
        {
            if (file == null) throw new FileNotFoundException("File not found at " + file.FileName);

            if (fileType == FileType.Word)
            {
                using (var richEdit = new RichEditDocumentServer())
                {
                    richEdit.LoadDocument(file.InputStream, DocumentFormat.OpenXml);
                    var document = richEdit.Document;

                    // Tách các đoạn văn bản
                    List<Doan> paragraphs = document.Paragraphs
                        .Select(p => new Doan
                        {
                            text = document.GetText(p.Range).Trim(),
                            isAnswer = !document.BeginUpdateCharacters(p.Range).HighlightColor.HasValue || (document.BeginUpdateCharacters(p.Range).Bold ?? false),
                        })
                        .Where(p => !string.IsNullOrEmpty(p.text)).ToList();
                    return XuLy(paragraphs);
                }
            }
            else if (fileType == FileType.Excel)
            {
                return new List<tblCauHoi>();
            }

            throw new NotSupportedException("Tệp không được hỗ trợ");
        }
        private static List<tblCauHoi> XuLy(List<Doan> paragraphs)
        {
            using (UnitOfWork unitOfWork = new UnitOfWork())
            {
                string bai = "", chude = "";
                if (paragraphs == null) throw new Exception("Tệp không có dữ liệu");

                List<tblCauHoi> dsCauHoi = new List<tblCauHoi>();
                tblCauHoi currentQuestion = null;
                int i = 1;
                foreach (Doan line in paragraphs)
                {
                    if (line.text.ToUpper().Contains("{S}"))
                    {
                        chude = line.text.Substring(3).Trim();
                        if (!chude.ToLower().Contains("chủ đề")) chude = "Chủ đề " + chude;
                    }
                    if (line.text.ToUpper().Contains("{U}")) bai = line.text.Substring(3).Trim();

                    //Chỗ này dùng để lấy thông tin của nội dung câu hỏi!
                    //Nếu như currentQuestion đã có thì thêm nó vào dsCauHoi sau đó tạo câu hỏi mới
                    string[] keywords = new[] { "{Q1}", "{Q2}", "{Q3}" };//Dấu hiện của nội dung câu hỏi
                    if (keywords.Any(keyword => line.text.ToUpper().Contains(keyword)))
                    {
                        if (currentQuestion != null)
                        {
                            dsCauHoi.Add(currentQuestion);
                        }

                        currentQuestion = new tblCauHoi(unitOfWork)
                        {
                            quizType = (short)line.text.Substring(2, 1).ToInt16(),
                            NoiDung = line.text.Substring(4).Trim(),
                            BaiSo = bai == "" ? -1 : int.Parse(bai),
                            ChuDe = chude == "" ? "Chưa chọn chủ đề" : (chude.Substring(0, 1).ToUpper() +
                                                                    chude.Substring(1, chude.Length - 3).ToLower() +
                                                                    chude.Substring(chude.Length - 2).ToUpper()),
                        };
                        i = 1;
                    }
                    else if (currentQuestion != null && !line.text.Contains("{S}") && !line.text.Contains("{U}"))
                    {
                        var tl = currentQuestion.GetType().GetProperty("TraLoi" + i++);
                        tl.SetValue(currentQuestion, line.text.Trim());
                        //Xử lý DapAn
                        switch ((QuizType)currentQuestion.quizType)
                        {
                            case QuizType.MotLuaChon: if (line.isAnswer) currentQuestion.DapAn = tl.Name; break;
                            case QuizType.NhieuLuaChon: if (line.isAnswer) currentQuestion.DapAn += (currentQuestion.DapAn == null ? "" : "╥") + tl.Name; break;
                        }

                    }
                }
                // Thêm câu hỏi cuối cùng (nếu có)
                if (currentQuestion != null)
                {
                    dsCauHoi.Add(currentQuestion);
                }

                return dsCauHoi;
            }
        }
        private static tblCauHoi MotLuaChon(UnitOfWork unitOfWork)
        {

            return new tblCauHoi(unitOfWork);
        }
    }

    public static class ChatGPT_API
    {
        //code đăng nhập ChatGPT Auth KQ7ZB4USWB1YJ53KSHMBWDDV
        readonly static string ChatGPT_API_Key = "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";
        public static string API_Key { get { return ChatGPT_API_Key; } }
    }
    public static class NewMethod
    {
        #region Chuyển fileType enum
        public static FileType? ToFileType(this string description)
        {
            foreach (FileType fileType in Enum.GetValues(typeof(FileType)))
            {
                if (fileType.ToDescriptionString() == description)
                    return fileType;
            }
            return null;
        }
        private static string ToDescriptionString(this Enum value)
        {
            FieldInfo fi = value.GetType().GetField(value.ToString());
            DescriptionAttribute[] attributes = (DescriptionAttribute[])fi.GetCustomAttributes(typeof(DescriptionAttribute), false);
            if (attributes != null && attributes.Length > 0)
                return attributes[0].Description;
            else
                return value.ToString();
        }
        #endregion

        private static Random rnd = new Random();
        public static string RandomString()
        {
            char firstChar = (char)rnd.Next('a', 'z' + 1);
            char secondChar = (char)rnd.Next('a', 'z' + 1);
            return new string(new char[] { firstChar, secondChar });
        }
        #region Kiểm tra đáp án của học sinh
        public static noiDungDaChamDiem KiemTraDapAn(this tblChiTietBangDiem chiTiet, double pointOfThiQuestion)
        {
            double diem = 0.0d;
            double diem1Cau = pointOfThiQuestion;
            string dapAnDung = chiTiet.MaCauHoi.getTextFromDapAn();
            bool d_s = false;
            switch (chiTiet.quizType)
            {
                case (short)QuizType.MotLuaChon:
                case (short)QuizType.SapXep:
                case (short)QuizType.GhepNoi:
                    if (dapAnDung == chiTiet.DapAnHocSinhChon)
                    {
                        d_s = true;
                        diem = diem1Cau;
                    }
                    break;
                case (short)QuizType.NhieuLuaChon:
                    if (chiTiet.quizType == (short)QuizType.NhieuLuaChon)
                    {
                        string[] das = dapAnDung.Split('╥');
                        string[] dahs = chiTiet.DapAnHocSinhChon.Split('╥');
                        d_s = das.All(x => dahs.Contains(x)) && dahs.All(x => das.Contains(x));
                        if (d_s) diem = diem1Cau;
                    }
                    break;
                case (short)QuizType.DragWord:
                    int soLuongDapAnDung = chiTiet.MaCauHoi.DapAn.Split('ß').Count();
                    double diem1Phan = (double)diem1Cau / soLuongDapAnDung;
                    string[] dsDapAnHocSinhChon = chiTiet.DapAnHocSinhChon.Split('ß');
                    string[] dsDapAnDung = dapAnDung.Split('ß');
                    for (int i = 0; i < soLuongDapAnDung; i++)
                    {
                        try
                        {
                            if (dsDapAnHocSinhChon[i] == dsDapAnDung[i])
                            {
                                diem += diem1Phan;
                            }
                        }
                        catch (IndexOutOfRangeException ex)
                        {
                            Console.WriteLine(ex.Message);
                            break;
                        }
                    }
                    if (diem == diem1Cau) d_s = true;
                    break;
                case (short)QuizType.TuLuan:
                    d_s = true;
                    if(chiTiet.DapAnHocSinhChon == "@@Chưa trả lời") dapAnDung = "@@Chưa trả lời";
                    break;
                case (short)QuizType.TrueFalse:
                    if (chiTiet.DapAnHocSinhChon == "@@Chưa trả lời")
                    {
                        dapAnDung = "@@Chưa trả lời";
                        break;
                    }
                    d_s = true;
                    dapAnDung = chiTiet.DapAnTrongCauHoi_bak;
                    string[] dapAns = chiTiet.DapAnTrongCauHoi_bak.Split('╥');
                    string[] dapAnHSChon = chiTiet.DapAnHocSinhChon.Split('╥');
                    var dapAn = dapAns[0].Split('ß').Zip(dapAns[1].Split('ß'), (text, value) => new TextValueViewModel { Text = text, Value = value }).OrderBy(o => o.Text).ToArray();
                    var hocSinhChon = dapAnHSChon[0].Split('ß').Zip(dapAnHSChon[1].Split('ß'), (text, value) => new TextValueViewModel { Text = text, Value = value }).OrderBy(o => o.Text).ToArray();
                    
                    var checkDapAn = dapAn.Zip(hocSinhChon, (da, hs) => da.Text == hs.Text && da.Value == hs.Value).ToArray();
                    foreach(var c in checkDapAn)
                    {
                        if (!c)
                        {
                            d_s = c;
                        }
                        else
                        {
                            diem += (double)diem1Cau / checkDapAn.Length;
                        }
                    }
                    break;
            }
            return new noiDungDaChamDiem() {chuaTraLoi=chiTiet.DapAnHocSinhChon=="@@Chưa trả lời", dapAn = dapAnDung, diem = diem, dung_sai = d_s, quizType = chiTiet.quizType, CauHoiId = chiTiet.MaCauHoi.Id };
        }

        public static string getTextFromDapAn(this tblCauHoi cauHoi)
        {
            string[] dapAns = new string[0];
            string result = "";
            switch (cauHoi.quizType)
            {
                //Lấy đáp án cho một lựa chọn
                case (short)QuizType.MotLuaChon:
                    return cauHoi.GetMemberValue(cauHoi.DapAn).ToString();
                //Lấy đáp án cho nhiều lựa chọn
                case (short)QuizType.NhieuLuaChon:
                    dapAns = cauHoi.DapAn.Split('╥');
                    dapAns.ForEach(x => result += "╥" + cauHoi.GetMemberValue(x).ToString());
                    return result;
                //Lấy đáp án cho sắp xếp và Dragword
                case (short)QuizType.SapXep:
                case (short)QuizType.DragWord:
                    dapAns = cauHoi.DapAn.Split('ß');
                    dapAns.ForEach(x => result += "ß" + cauHoi.GetMemberValue(x).ToString());
                    result = result.Substring(1, result.Length - 1);
                    return result;
                //lấy đáp án cho ghép nối
                case (short)QuizType.GhepNoi:
                    string daHang = "";//Đáp an theo từng dòng trong ghép nối
                    dapAns = cauHoi.DapAn.Split('ß');
                    foreach (string dapan in dapAns)
                    {
                        daHang = "";
                        foreach (string da in dapan.Split('╥'))
                        {
                            daHang += "╥" + cauHoi.GetMemberValue(da).ToString();
                        }
                        daHang = daHang.Substring(1, daHang.Length - 1);
                        result += "ß" + daHang;
                    }
                    result = result.Substring(1, result.Length - 1);
                    return result;
                case (short)QuizType.TuLuan:
                    return cauHoi.DapAn;
                case (short)QuizType.TrueFalse:
                    dapAns = cauHoi.DapAn.Split('╥')[0].Split('ß');
                    daHang = "";
                    foreach (string dapan in dapAns)
                    {
                        daHang += "ß" + cauHoi.GetMemberValue(dapan).ToString();
                    }
                    result = daHang.Right(daHang.Length - 1);
                    result = result.Replace("ß", "<br/>");
                    return result;
            }
            return "@@Chưa trả lời";
        }
        #endregion

        public static CauHoiViewModel TronTraLoi(this CauHoiViewModel cauHoi)
        {
            try
            {
                switch (cauHoi.quizType)
                {
                    case (int)QuizType.MotLuaChon:
                        MotLuaChon(cauHoi);
                        break;
                    case (int)QuizType.NhieuLuaChon:
                        NhieuLuaChon(cauHoi);
                        break;
                    case (int)QuizType.SapXep:
                        SapXep(cauHoi);
                        break;
                    case (int)QuizType.DragWord:
                        DragWord(cauHoi);
                        break;
                    case (int)QuizType.GhepNoi:
                        GhepNoi(cauHoi);
                        break;
                    default: throw new Exception();
                }
                return cauHoi;
            }
            catch
            {
                return new CauHoiViewModel();
            }
        }
        public static List<TextValueViewModel> TronTraLoi(this List<TextValueViewModel> models)
        {
            List<TextValueViewModel> result = new List<TextValueViewModel>();
            while (models.Count > 0)
            {
                int index = rnd.Next(0, models.Count);
                result.Add(models[index]);
                models.RemoveAt(index);
            }
            return result;
        }
        private static void GhepNoi(CauHoiViewModel cauHoi)
        {
            List<string> tl = new List<string>();
            List<string> tlPicSauKhiDoi = new List<string>();
            tl = new List<string> { cauHoi.TraLoi5, cauHoi.TraLoi6, cauHoi.TraLoi7, cauHoi.TraLoi8 };
            tl = tl.RndTraLoi(cauHoi.quizType, out tlPicSauKhiDoi);
            //Gán lại câu trả lời
            cauHoi.TraLoi5 = tl[0];
            cauHoi.TraLoi6 = tl[1];
            cauHoi.TraLoi7 = tl[2];
            cauHoi.TraLoi8 = tl[3];
        }
        private static void DragWord(CauHoiViewModel cauHoi)
        {
            NhieuLuaChon(cauHoi);
        }
        private static void SapXep(CauHoiViewModel cauHoi)
        {
            NhieuLuaChon(cauHoi);
        }
        private static void NhieuLuaChon(CauHoiViewModel cauHoi)
        {
            List<string> tl = new List<string>();
            tl = new List<string> { cauHoi.TraLoi1, cauHoi.TraLoi3, cauHoi.TraLoi2, cauHoi.TraLoi4 };
            if (cauHoi.TraLoi5 != null) tl.Add(cauHoi.TraLoi5);
            if (cauHoi.TraLoi6 != null) tl.Add(cauHoi.TraLoi6);
            if (cauHoi.TraLoi7 != null) tl.Add(cauHoi.TraLoi7);
            if (cauHoi.TraLoi8 != null) tl.Add(cauHoi.TraLoi8);
            tl = tl.RndTraLoi(cauHoi.quizType);
            //Gán lại câu trả lời
            cauHoi.TraLoi1 = tl[0];
            cauHoi.TraLoi2 = tl[1];
            cauHoi.TraLoi3 = tl[2];
            cauHoi.TraLoi4 = tl[3];
            if (cauHoi.TraLoi5 != null) cauHoi.TraLoi5 = tl[4];
            if (cauHoi.TraLoi6 != null) cauHoi.TraLoi6 = tl[5];
            if (cauHoi.TraLoi7 != null) cauHoi.TraLoi7 = tl[6];
            if (cauHoi.TraLoi8 != null) cauHoi.TraLoi8 = tl[7];
        }
        private static void MotLuaChon(this CauHoiViewModel cauHoi)
        {
            List<string> tl = new List<string>();
            List<string> tlPicSauKhiDoi = new List<string>();
            tl = new List<string> { cauHoi.TraLoi1, cauHoi.TraLoi2, cauHoi.TraLoi3, cauHoi.TraLoi4 };
            tl = tl.RndTraLoi(cauHoi.quizType, out tlPicSauKhiDoi);
            //Gán lại câu trả lời
            cauHoi.TraLoi1 = tl[0];
            cauHoi.TraLoi2 = tl[1];
            cauHoi.TraLoi3 = tl[2];
            cauHoi.TraLoi4 = tl[3];
        }
        /// <summary>
        /// Xáo trộn nội dung câu trả lời
        /// </summary>
        /// <param name="traLoi"></param>
        /// <param name="quizType"></param>
        /// <param name="tlPicSauKhiDoi"></param>
        /// <param name="PicPath"></param>
        /// <returns></returns>
        private static List<string> RndTraLoi(this List<string> traLoi, int quizType, out List<string> tlPicSauKhiDoi, List<string> PicPath = null)
        {
            List<string> tlSauKhiDoi = new List<string>();
            List<string> _tlPicSauKhiDoi = new List<string>();
            string str = "";
            while (traLoi.Count > 0)
            {
                int index = rnd.Next(0, traLoi.Count);
                str += index.ToString();
                tlSauKhiDoi.Add(traLoi[index]);
                traLoi.RemoveAt(index);
                if (quizType == (int)QuizType.MotLuaChon && PicPath != null)
                {
                    _tlPicSauKhiDoi.Add(PicPath[index]);
                    PicPath.RemoveAt(index);
                }
            }
            tlPicSauKhiDoi = _tlPicSauKhiDoi;
            return tlSauKhiDoi;
        }
        private static List<string> RndTraLoi(this List<string> traLoi, int quizType)
        {
            List<string> tlSauKhiDoi = new List<string>();
            List<string> _tlPicSauKhiDoi = new List<string>();
            while (traLoi.Count > 0)
            {
                int index = rnd.Next(0, traLoi.Count);
                tlSauKhiDoi.Add(traLoi[index]);
                traLoi.RemoveAt(index);
            }
            return tlSauKhiDoi;
        }
        public static string toQuizTypeString(this int quizType)
        {
            switch (quizType)
            {
                case (int)QuizType.MotLuaChon:
                    return "motluachon";
                case (int)QuizType.NhieuLuaChon:
                    return "nhieuluachon";
                case (int)QuizType.GhepNoi:
                    return "ghepnoi";
                case (int)QuizType.SapXep:
                    return "sapxep";
                case (int)QuizType.TuLuan:
                    return "tuluan";
                case (int)QuizType.DragWord:
                    return "dragword";
                case (int)QuizType.TrueFalse:
                    return "truefalse";
                default:
                    return "Unknown";

            }
        }
        public static string HtmlToString(this string htmlStr)
        {
            HtmlDocument htmlDocument = new HtmlDocument();
            htmlDocument.LoadHtml(htmlStr);
            // Select all <p> elements and replace them with <br/> elements
            foreach (var paragraph in htmlDocument.DocumentNode.SelectNodes("//p"))
            {
                var brElement = HtmlNode.CreateNode("<br/>");
                paragraph.ParentNode.ReplaceChild(brElement, paragraph);
            }

            // Get the modified HTML
            string modifiedHtml = htmlDocument.DocumentNode.OuterHtml;
            return modifiedHtml;
        }
        public static string HtmlToString(this string htmlStr, int wordCount)
        {
            HtmlDocument htmlDocument = new HtmlDocument();
            htmlDocument.LoadHtml(htmlStr);
            // Select all <p> elements and replace them with <br/> elements
            foreach (var paragraph in htmlDocument.DocumentNode.SelectNodes("//p"))
            {

                var textContent = paragraph.InnerText;
                textContent = textContent.Trim();
                paragraph.InnerHtml = textContent + "@thuan@";
            }

            // Get the modified HTML
            string modifiedHtml = htmlDocument.DocumentNode.InnerText.Replace("@thuan@", "<br/>");
            return modifiedHtml.Substring(0, wordCount);
        }
        public static string SaveLargeDataToSQLServer(this DataTable dt, string destinationTabelName, string strConnection)
        {
            string strConn = strConnection.Replace(strConnection.Split(';')[0] + ";", "");
            //string strConn = strConnection;
            using (SqlConnection cn = new SqlConnection(strConn))
            {
                cn.Open();
                using (SqlBulkCopy bc = new SqlBulkCopy(cn))
                {
                    bc.DestinationTableName = destinationTabelName;
                    foreach (var column in dt.Columns)
                    {
                        bc.ColumnMappings.Add(column.ToString(), column.ToString());
                    }
                    try
                    {
                        bc.WriteToServer(dt);
                        return "OK";
                    }
                    catch (Exception ex)
                    {
                        return ex.Message;
                    }
                }
            }
        }
        public static string Left(this string sValue, int iMaxLength)
        {
            //Check if the value is valid
            if (string.IsNullOrEmpty(sValue))
            {
                //Set valid empty string as string could be null
                sValue = string.Empty;
            }

            if(iMaxLength < 0) iMaxLength = sValue.Length+iMaxLength;

            if (sValue.Length > iMaxLength)
            {
                //Make the string no longer than the max length
                sValue = sValue.Substring(0, iMaxLength);
            }

            //Return the string
            return sValue;
        }
        public static string Right(this string sValue, int iMaxLength)
        {
            if (iMaxLength < 0) iMaxLength = sValue.Length + iMaxLength;
            //Check if the value is valid
            if (string.IsNullOrEmpty(sValue))
            {
                //Set valid empty string as string could be null
                sValue = string.Empty;
            }
            else if (sValue.Length >= iMaxLength)
            {
                //Make the string no longer than the max length
                sValue = sValue.Substring(sValue.Length- iMaxLength, iMaxLength);
            }

            //Return the string
            return sValue;
        }
        public static string ToString(this string[] arr, String delimiter)
        {
            if (arr == null) return null;
            if (arr.Length == 0) return null;
            if (arr.Length == 1) return arr[0].ToString();
            StringBuilder sb = new StringBuilder();
            foreach (string obj in arr)
                sb.Append(obj.ToString()).Append(delimiter);
            return sb.Remove(sb.Length - 1, 1).ToString();
        }
        public static string[] ToStringArray(this Newtonsoft.Json.Linq.JArray str)
        {
            return ((Newtonsoft.Json.Linq.JArray)str).Select(i => i.ToString()).ToArray();
        }
        public static string[] ToStringArray(this string s)
        {
            if (s == null) return new string[1];
            string[] sA = s.Split(',');
            return sA.ToArray();
        }
        public static string SelectDataToString(this DevExpress.Xpo.DB.SelectedData data, bool getHeader = false)
        {
            string result = "[";
            if (!getHeader)
            {
                foreach (DevExpress.Xpo.DB.SelectStatementResultRow r in data.ResultSet[1].Rows)
                {
                    int i = 0;
                    result += "{";
                    foreach (var pro in r.Values)
                    {
                        result += "\"" + data.ResultSet[0].Rows[i].Values[0] + "\":\"" + pro + "\","; i++;
                    }
                    result = result.TrimEnd(',');
                    result += "},";
                }
                result = result.TrimEnd(',');
                result += "]";
            }
            else
            {
                List<string> list = new List<string>() { "int32", "int64", "double", "single" };
                foreach (DevExpress.Xpo.DB.SelectStatementResultRow r in data.ResultSet[0].Rows)
                {
                    string[] option = new string[] { "\"dataField\"", "\"SQLType\"", "\"dataType\"" };
                    int j = 0;
                    result += "{";
                    foreach (var pro in r.Values)
                    {
                        string optionValue = r.Values[j].ToString();
                        if (j > 0) optionValue = optionValue.ToLower();
                        if (list.Contains(optionValue)) optionValue = "number";
                        result += option[j] + ":\"" + optionValue + "\",";
                        j++;
                    }
                    result = result.TrimEnd(',');
                    result += "},";
                }
                result = result.TrimEnd(',');
                result += "]";
            }
            return result;
        }
        /// <summary>
        /// Chuyển SelectedData sang 1 class cụ thể
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="data"></param>
        /// <returns></returns>
        public static List<T> CastTo<T>(this DevExpress.Xpo.DB.SelectedData data) where T : class
        {
            //DevExpress.Xpo.Session session = new DevExpress.Xpo.Session();
            T entity = (T)Activator.CreateInstance(typeof(T));
            int tongSoProperties = data.ResultSet[0].Rows.Length;
            Dictionary<int, string> sort = new Dictionary<int, string>();
            List<SelectStatementResultRow> dt = new List<SelectStatementResultRow>();
            if (data.ResultSet.Count() == 1)
                dt = data.ResultSet[0].Rows.ToList();
            else dt = data.ResultSet[1].Rows.ToList();
            //Vòng này dùng để sắp xếp thứ tự các Properties theo entity đưa vào
            foreach (var pro in entity.GetType().GetProperties())
            {
                if (pro.PropertyType.BaseType == typeof(DevExpress.Xpo.XPBaseCollection)) break;
                for (int i = 0; i < tongSoProperties; i++)
                {
                    if (!data.ResultSet[0].Rows.Select(x => x.Values[0]).ToList().Contains(pro.Name)) break;
                    if (data.ResultSet[0].Rows[i].Values[0].ToString() == pro.Name)
                    {
                        sort.Add(i, pro.Name);
                        break;
                    }
                }
            }
            int row = 0;

            List<T> result = new List<T>();
            foreach (DevExpress.Xpo.DB.SelectStatementResultRow r in dt)
            {
                entity = (T)Activator.CreateInstance(typeof(T));//Không có dòng này thì tất cả record sau khi xử lý đề giống nhau
                foreach (var pro in entity.GetType().GetProperties())
                {
                    if (!data.ResultSet[0].Rows.Select(x => x.Values[0]).ToList().Contains(pro.Name))
                        continue;
                    object value = data.ResultSet[1].Rows[row].Values[sort.Single(x => x.Value == pro.Name).Key];
                    if (pro.PropertyType == typeof(string[]) && pro.Name == "DapAn")
                        value = value.ToString().ToStringArray(data.ResultSet[1].Rows[row].Values[sort.Single(x => x.Value == "quizType").Key].ToInt32());
                    else if (pro.PropertyType == typeof(string))
                        value = value == null ? null : value.ToString();
                    else if (pro.PropertyType == typeof(bool))
                        value = Convert.ToBoolean(value);
                    else if (pro.PropertyType == typeof(int[]))
                    {
                        value = value == null ? null : value.ToString().ToIntArray();
                    }
                    entity.SetPropertyValue(pro.Name, value);
                }
                result.Add(entity); row++;
            }
            return result;
        }

        /// <summary>
        /// Chuyển SelectStatementResult sang 1 model dữ liệu khác.</br>
        /// Lưu ý: Các thuộc tính trong Result và model phải tương ứng nhau</br>
        /// Ví dụ: Trong Result(Id, NoiDung, HinhAnh) ==> model(Id, NoiDung, HinhAnh)
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="data"></param>
        /// <returns></returns>
        public static List<T> CastTo<T>(this DevExpress.Xpo.DB.SelectStatementResult data) where T : class
        {
            //DevExpress.Xpo.Session session = new DevExpress.Xpo.Session();
            T entity = (T)Activator.CreateInstance(typeof(T));
            List<T> result = new List<T>();
            int row = 0;
            foreach (DevExpress.Xpo.DB.SelectStatementResultRow r in data.Rows)
            {
                entity = (T)Activator.CreateInstance(typeof(T));//Không có dòng này thì tất cả record sau khi xử lý đề giống nhau
                System.Reflection.PropertyInfo[] propertyInfos = entity.GetType().GetProperties();
                foreach (var pro in propertyInfos)
                {
                    int index = propertyInfos.FindIndex(x => x.Name == pro.Name);
                    if (index == -1)
                        continue;
                    object value = r.Values[index];
                    if (pro.PropertyType == typeof(string[]) && pro.Name == "DapAn")
                        value = value.ToString().ToStringArray(r.Values[propertyInfos.FindIndex(x => x.Name == "quizType")].ToInt32());
                    else if (pro.PropertyType == typeof(string))
                        value = value == null ? null : value.ToString();
                    else if (pro.PropertyType == typeof(bool))
                        value = Convert.ToBoolean(value);
                    else if (pro.PropertyType == typeof(int[]))
                    {
                        value = value == null ? null : value.ToString().ToIntArray();
                    }
                    entity.SetPropertyValue(pro.Name, value);
                }
                result.Add(entity); row++;
            }
            return result;
        }
        static public T CastTo<T>(this object obj) where T : class
        {
            T entity = (T)Activator.CreateInstance(typeof(T));
            foreach (var pro in entity.GetType().GetProperties())
            {
                if (obj.GetType().GetProperties().AsEnumerable().Where(x => x.Name == pro.Name).Any())
                {
                    object value = obj.GetPropertyValue(pro.Name);
                    if (pro.PropertyType == typeof(string))
                        value = value == null ? null : value.ToString();
                    else if (pro.PropertyType == typeof(bool))
                        value = Convert.ToBoolean(value);
                    else if (value.GetType().BaseType == typeof(XPLiteObject))
                        value = value.GetPropertyValue(pro.Name);
                    entity.SetPropertyValue(pro.Name, value);
                }
            }
            return entity;
        }
        static void SetPropertyValue(this object obj, string propName, object value)
        {
            obj.GetType().GetProperty(propName).SetValue(obj, value, null);
        }
        static object GetPropertyValue(this object obj, string proName)
        {
            return obj.GetType().GetProperty(proName).GetValue(obj);
        }
        public static string[] ToStringArray(this string str, int quizType)
        {
            List<string> list = new List<string>();

            switch (quizType)
            {
                case (int)QuizType.MotLuaChon:
                case (int)QuizType.NhieuLuaChon:
                case (int)QuizType.TrueFalse:
                    list = str.Split('╥').ToList();
                    return list.ToArray();
                case (int)QuizType.GhepNoi:
                    return new string[1] { "TraLoi1╥TraLoi5ßTraLoi2╥TraLoi6ßTraLoi3╥TraLoi7ßTraLoi4╥TraLoi8" };
                case (int)QuizType.SapXep:
                case (int)QuizType.DragWord:
                case (int)QuizType.TuLuan: return new string[1] { str };
            }
            return new string[1];
        }
        private static int[] ToIntArray(this string str)
        {
            string[] array = str.Split(',');
            List<int> result = new List<int>();
            foreach (string s in array)
            {
                result.Add(Convert.ToInt32(s));
            }
            return result.ToArray();
        }
        /// <summary>
        /// Lấy nội dung file mẫu từ phía server và trả về kiểu byte[]
        /// </summary>
        /// <param name="pathFile">Đường dẫn đến tập tin mẫu trên server</param>
        /// <returns></returns>
        /// <exception cref="System.IO.IOException"></exception>
        public static (byte[], string) GetDownloadContent(FileType fileType, ObjectType objectType)
        {
            string path = "/App_Data/";
            string fileName = objectType == ObjectType.HocSinh ? "HocSinh" : "CauHoi";
            fileName += fileType == FileType.Word ? ".docx" : ".xlsx";
            HttpContext context = HttpContext.Current;
            string pathFile = context.Server.MapPath(path + fileName);
            byte[] data;
            using (System.IO.FileStream fs = System.IO.File.OpenRead(pathFile))
            {
                data = new byte[fs.Length];
                int br = fs.Read(data, 0, data.Length);
                if (br != fs.Length)
                    throw new System.IO.IOException(pathFile);
                fs.Close();
            }
            return (data, fileName);
        }
    }
    public static class Setting
    {
        public const string GoogleRecaptchaSecretKey = "6LfVM74nAAAAAOrwOU_qrMMJw9vTCSYghx10A9SQ";
        public const string GoogleRecaptchaSiteKey = "6LfVM74nAAAAAA-FusKCRNIwmRKoOtsGdexkbap1";
        public const string GetImagePath = "/Images_Store/";
        public const string ImageBaiHoc = "/Images_BaiHoc/";
        public static readonly string[] ImageExtensions = { ".jpg", ".jpeg", ".jpe", ".png", ".webp" };
        private static Mode _Debug = (Mode)1;
        public static Mode getMode { get { return _Debug; } }
        public static Mode setMode { set { _Debug = value; } }
        public const string ftpUrl = "ftp://103.28.36.192/";
        public enum Mode
        {
            Debug = 1,
            Release = 2
        }
        public static bool Debug = false;
    }
    public static class UploadFileByFTP
    {
        #region Upload file
        public static void DoUpload(string pathFiles, string fileNameToSave, WebClient _request)
        {
            WebClient request = new WebClient()
            {
                Credentials = _request.Credentials
            };

            string url = Setting.ftpUrl + Setting.GetImagePath + fileNameToSave;
            Uri uri = new Uri(url);
            string PathOfFileToUpload = pathFiles;

            request.UploadFileAsync(uri, "STOR", PathOfFileToUpload);
        }
        #endregion
    }
    public static class CNString
    {
        #region Mã hóa dữ liệu
        readonly static string PasswordHash = "Tr@nMinhThu@n";
        readonly static string SaltKey = "ThuyDuong_H@iLam";
        readonly static string VIKey = "@1B2c3D4e5f6G7H8";
        public static string Encrypt(this string str)
        {
            if (str == null) return null;
            string result = "";
            byte[] plainTextByte = Encoding.UTF8.GetBytes(str);
            byte[] keyBytes = new Rfc2898DeriveBytes(PasswordHash, Encoding.ASCII.GetBytes(SaltKey)).GetBytes(256 / 8);
            var symmatrickey = new RijndaelManaged() { Mode = CipherMode.CBC, Padding = PaddingMode.Zeros };
            var encrytor = symmatrickey.CreateEncryptor(keyBytes, Encoding.ASCII.GetBytes(VIKey));

            byte[] cipherTextBytes;
            using (var memoryStram = new System.IO.MemoryStream())
            {
                using (var cryptoStream = new CryptoStream(memoryStram, encrytor, CryptoStreamMode.Write))
                {
                    cryptoStream.Write(plainTextByte, 0, plainTextByte.Count());
                    cryptoStream.FlushFinalBlock();
                    cipherTextBytes = memoryStram.ToArray();
                    cryptoStream.Close();
                }
                memoryStram.Close();
            }
            result = Convert.ToBase64String(cipherTextBytes);
            return result;
        }
        public static string Decrypt(this string str)
        {
            try
            {
                if (str == null) return "";
                string result = "";
                str = str.Replace(" ", "+");//Dòng code này để thay thế khoảng trắng thành dấu cộng để không bị lỗi lúc giải mãi
                byte[] cipherTextBytes = Convert.FromBase64String(str);
                byte[] keyBytes = new Rfc2898DeriveBytes(PasswordHash, Encoding.ASCII.GetBytes(SaltKey)).GetBytes(256 / 8);
                var symmetricKey = new RijndaelManaged() { Mode = CipherMode.CBC, Padding = PaddingMode.None };
                var decryptor = symmetricKey.CreateDecryptor(keyBytes, Encoding.ASCII.GetBytes(VIKey));
                var memoryStream = new System.IO.MemoryStream(cipherTextBytes);
                var crytoStream = new CryptoStream(memoryStream, decryptor, CryptoStreamMode.Read);
                byte[] plaintTextBytes = new byte[cipherTextBytes.Length];
                int decryptedByreCount = crytoStream.Read(plaintTextBytes, 0, plaintTextBytes.Length);
                memoryStream.Close();
                crytoStream.Close();
                result = Encoding.UTF8.GetString(plaintTextBytes, 0, decryptedByreCount).TrimEnd("\0".ToCharArray());
                return result;
            }
            catch
            {
                return "false";
            }
        }
        public static (string,EncryptionResult) DecryptWithResult(this string str)
        {
            try
            {
                string result = str.Decrypt();
                return (result, EncryptionResult.Success);
            }
            catch
            {
                return ("false",EncryptionResult.Error);
            }
        }
        #endregion
    }
    public static class Extention
    {
        public static string ToQuizType(this short ob)
        {
            switch (ob)
            {
                case 1: return "Một lựa chọn";
                case 2: return "Nhiều lựa chọn";
                case 3: return "Ghép nối";
                case 4: return "Sắp xếp";
                case 5: return "Tự luận";
                case 6: return "Kéo thả";
                case 7: return "Đúng/Sai";
                default:return "";
            }
        }
        public static string ToBase64String(this object ob)
        {
            if (ob == null) return null;
            using (MemoryStream ms = new MemoryStream())
            {
                new BinaryFormatter().Serialize(ms, ob);
                return Convert.ToBase64String(ms.ToArray());
            }
        }
        public static byte[] ToByteArray(this object ob)
        {
            if (ob == null) return null;
            BinaryFormatter bf = new BinaryFormatter();
            using (MemoryStream ms = new MemoryStream())
            {
                bf.Serialize(ms, ob);
                return ms.ToArray();
            }
        }
        public static int ToInt16(this object ob)
        {
            if (ob == null) return -1;
            return Convert.ToInt32(ob);
        }
        public static int ToInt32(this object ob)
        {
            return Convert.ToInt32(ob);
        }
    }
    public static class EmailProcess
    {
        public static string GeneralPassCode(int length)
        {
            string password = System.Guid.NewGuid().ToString("N").ToLower()
                      .Replace("1", "").Replace("o", "").Replace("0", "")
                      .Substring(0, length);
            return password;
        }
        /// <summary>
        /// Hàm gửi email
        /// </summary>
        /// <param name="address">Địa chỉ email người nhận</param>
        /// <param name="name">Tên người nhận (Không muốn hoặc không thể lấy được tên thì để gì khác "" cũng được)</param>
        /// <param name="subject">Chủ đề email</param>
        /// <param name="message">Nội dung email</param>
        /// <returns></returns>
        public static bool SendEmail(string address, string name, string subject = "", string message = "")
        {
            string email = "tranthuan.firedragon@gmail.com";
            string password = "/Um0jLiOjzegZAQegfEXrOtY4+3RZxOT1qweQ12PScY=";
            MailAddress fromAddress = new MailAddress(email, "NAK Team");


            MailAddress toAddress = new MailAddress(address, name);

            using (SmtpClient smtpClient = new SmtpClient()
            {
                Host = "smtp.gmail.com",
                Port = 587,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(fromAddress.Address, password.Decrypt()
                            .Replace("nIPpVzQHsg4xxhhUVppMtg==".Decrypt(), "")),
                EnableSsl = true,
            })
            {
                using (MailMessage msg = new MailMessage(fromAddress, toAddress)
                {

                    Priority = MailPriority.High,
                    IsBodyHtml = true,
                })
                {
                    try
                    {
                        if (message == "")
                            //Tạm thời để đây
                            msg.Body = $"Nội dung liên hệ:<br/> <b>{message.Replace("\r\n", "<br/>")}</b><br/>Liên hệ lại theo: <b>{address}</b>";
                        else
                            message = message.Replace("\r\n", "<br/>");
                        msg.Body = message;

                        if (subject == "")
                            msg.Subject = $"Có liên hệ từ {name}";//Tạm thời để đây
                        else
                            msg.Subject = subject;

                        smtpClient.Send(msg);
                        return true;
                    }
                    catch
                    {
                        return false;
                    }
                }
            }
        }
        public static EmailChecker.ResultOfEmail PhanHoiEmailLienHe(string address, string name)
        {
            string email = "tranthuan.firedragon@gmail.com";
            string password = "/Um0jLiOjzegZAQegfEXrOtY4+3RZxOT1qweQ12PScY=";
            MailAddress fromAddress = new MailAddress(email, "NAK Team");

            MailAddress toAddress = new MailAddress(address, name);

            //Thêm phần kiểm tra valid email để hạn chế người ta vượt qua API
            EmailChecker.ResultOfEmail chk = CheckEmailExists(address);

            if (chk != EmailChecker.ResultOfEmail.EmailExists) { return chk; }

            using (System.Net.Mail.SmtpClient smtpClient = new System.Net.Mail.SmtpClient()
            {
                Host = "smtp.gmail.com",
                Port = 587,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(fromAddress.Address, password.Decrypt()
                            .Replace("nIPpVzQHsg4xxhhUVppMtg==".Decrypt(), "")),
                EnableSsl = true,
            })
            {
                using (MailMessage message = new MailMessage(fromAddress, toAddress)
                {
                    Subject = "NAK Team auto email - Trắc nghiệm Online",
                    Body = $"Xin chào! {toAddress.DisplayName}!<br/>Cảm ơn bạn đã gửi thư đến NAK Team! Chúng tôi sẽ trả lời thư bạn sớm nhất có thể.",
                    Priority = MailPriority.High,
                    IsBodyHtml = true,
                })
                {
                    try
                    {
                        switch (CheckEmailExists(address))
                        {
                            case EmailChecker.ResultOfEmail.EmailExists:
                                smtpClient.Send(message);
                                return EmailChecker.ResultOfEmail.EmailExists;
                            case EmailChecker.ResultOfEmail.EmailDoNotExists:
                                return EmailChecker.ResultOfEmail.EmailDoNotExists;
                            default:
                                return EmailChecker.ResultOfEmail.CanNotConnectToDomain;
                        }
                    }
                    catch (Exception e)
                    {
                        Console.Write(e.InnerException);
                        return EmailChecker.ResultOfEmail.CanNotConnectToDomain;
                    }
                }
            }
        }
        public static bool SendEmailThongBaoLienHe(string address, string name, string subject = "", string message = "")
        {
            if (message.Length <= 50 || address.EndsWith(".ru") || name.Contains("BAM")) return false;

            string email = "tranthuan.firedragon@gmail.com";
            string password = "/Um0jLiOjzegZAQegfEXrOtY4+3RZxOT1qweQ12PScY=";
            MailAddress fromAddress = new MailAddress(email, "NAK Team");


            MailAddress toAddress = new MailAddress(email, "NAK Team");

            //Thêm phần kiểm tra valid email để hạn chế người ta vượt qua API
            EmailChecker.ResultOfEmail chk = CheckEmailExists(address);

            if (chk != EmailChecker.ResultOfEmail.EmailExists) { return false; }

            using (System.Net.Mail.SmtpClient smtpClient = new System.Net.Mail.SmtpClient()
            {
                Host = "smtp.gmail.com",
                Port = 587,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(fromAddress.Address, password.Decrypt()
                            .Replace("nIPpVzQHsg4xxhhUVppMtg==".Decrypt(), "")),
                EnableSsl = true,
            })
            {
                using (MailMessage msg = new MailMessage(fromAddress, toAddress)
                {

                    Priority = MailPriority.High,
                    IsBodyHtml = true,
                })
                {
                    try
                    {
                        msg.Body = $"Nội dung liên hệ:<br/> <b>{message.Replace("\r\n", "<br/>")}</b><br/>Liên hệ lại theo: <b>{address}</b>";

                        msg.Subject = $"Trắc nghiệm online - Có liên hệ từ {name}";

                        smtpClient.Send(msg);
                        return true;
                    }
                    catch
                    {
                        return false;
                    }
                }
            }
        }

        static EmailChecker.ResultOfEmail CheckEmailExists(string emailName)
        {
            EmailChecker emailChecker = new EmailChecker();
            return emailChecker.chkEmailExist(emailName);
        }
    }
    public class EmailChecker
    {

        public enum ResultOfEmail
        {
            CanNotConnectToDomain,
            EmailDoNotExists,
            ConnectSuccess,
            EmailExists
        }

        //Use this method to check the email address whether available
        public ResultOfEmail chkEmailExist(string email)
        {
            ResultOfEmail rsl = ResultOfEmail.EmailExists;

            try
            {
                string apiKey = "65a40b92f2c266dfac0191541b3b4cac5ff0134e5304413e72468c593a15"; // Replace API_KEY with your API Key
                string emailToValidate = email; // Email address which need to be verified
                string responseString = "";
                string apiURL = "http://api.quickemailverification.com/v1/verify?email=" + HttpUtility.UrlEncode(emailToValidate) + "&apikey=" + apiKey;

                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(apiURL);
                request.Method = "GET";

                using (WebResponse response = request.GetResponse())
                {
                    using (StreamReader ostream = new StreamReader(response.GetResponseStream()))
                    {
                        responseString = ostream.ReadToEnd();
                        var oResponse = Newtonsoft.Json.JsonConvert.DeserializeObject<Controllers.EmailVerifyResponse>(responseString);
                        rsl = oResponse.result == "valid" ? ResultOfEmail.EmailExists : ResultOfEmail.EmailDoNotExists;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.Write(ex.Message);
                rsl = ResultOfEmail.EmailDoNotExists;
            }

            return rsl;
        }
        static public ResultOfEmail CheckEmailExists(string email)
        {
            try
            {
                var domain = email.Substring(email.IndexOf('@') + 1);
                using var client = new TcpClient();
                client.Connect("gmail-smtp-in.l.google.com", 25); // Kết nối đến cổng SMTP

                string CRLF = "\r\n";
                byte[] dataBuffer;
                string ResponseString;
                NetworkStream netStream = client.GetStream();
                StreamReader reader = new StreamReader(netStream);
                ResponseString = reader.ReadLine();
                /* Perform HELO to SMTP Server and get Response */
                dataBuffer = BytesFromString("HELO KirtanHere" + CRLF);
                netStream.Write(dataBuffer, 0, dataBuffer.Length);
                ResponseString = reader.ReadLine();
                dataBuffer = BytesFromString("MAIL FROM:<vf.tmthuan@gmail.com>" + CRLF);
                netStream.Write(dataBuffer, 0, dataBuffer.Length);
                ResponseString = reader.ReadLine();
                /* Read Response of the RCPT TO Message to know from google if it exist or not */
                dataBuffer = BytesFromString("RCPT TO:<" + email + ">" + CRLF);
                netStream.Write(dataBuffer, 0, dataBuffer.Length);
                ResponseString = reader.ReadLine();
                if (GetResponseCode(ResponseString) == 550)
                {
                    quitConnection(client);
                    return ResultOfEmail.EmailDoNotExists;
                }
                quitConnection(client);
                return ResultOfEmail.EmailExists;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return ResultOfEmail.CanNotConnectToDomain;
            }
        }
        static private void quitConnection(TcpClient client, string CRLF = "\r\n")
        {
            byte[] dataBuffer;
            NetworkStream netStream = client.GetStream();
            /* QUITE CONNECTION */
            dataBuffer = BytesFromString("QUITE" + CRLF);
            netStream.Write(dataBuffer, 0, dataBuffer.Length);
            client.Close();
        }
        static private byte[] BytesFromString(string str)
        {
            return Encoding.ASCII.GetBytes(str);
        }

        static private int GetResponseCode(string ResponseString)
        {
            return int.Parse(ResponseString.Substring(0, 3));
        }
    }
    public class BagError
    {
        public BagError() { _error = false; _message = ""; }
        public bool _error { get; set; }
        public string _message { get; set; }
    }
}
