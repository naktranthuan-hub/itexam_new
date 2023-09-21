using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Runtime.Serialization.Formatters.Binary;
using System.IO;
using System.Net.Mail;
using System.Net;
using System.Web;
using System.Data;
using System.Data.SqlClient;
using System.Collections.Generic;
using HtmlAgilityPack;

namespace TracNghiemHocSinh
{
    public static class NewMethod
    {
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
        public static string HtmlToString(this string htmlStr,int wordCount)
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
            string modifiedHtml = htmlDocument.DocumentNode.InnerText.Replace("@thuan@","<br/>");
            return modifiedHtml.Substring(0,wordCount);
        }
        public static string SaveLargeDataToSQLServer(this DataTable dt, string destinationTabelName,string strConnection)
        {
            string strConn = strConnection.Replace(strConnection.Split(';')[0]+";","");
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
            else if (sValue.Length > iMaxLength)
            {
                //Make the string no longer than the max length
                sValue = sValue.Substring(0, iMaxLength);
            }

            //Return the string
            return sValue;
        }
        public static string ToString(this string[] arr, String delimiter)
        {
            if (arr == null) return null;
            if(arr.Length == 0) return null;
            if(arr.Length ==1)return arr[0].ToString();
            StringBuilder sb = new StringBuilder();
            foreach (string obj in arr)
                sb.Append(obj.ToString()).Append(delimiter);
            return sb.Remove(sb.Length-1,1).ToString();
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
        public static string SelectDataToString(this DevExpress.Xpo.DB.SelectedData data,bool getHeader=false)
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
            else {
                List<string> list = new List<string>() { "int32","int64","double","single"};
                foreach (DevExpress.Xpo.DB.SelectStatementResultRow r in data.ResultSet[0].Rows)
                {
                    string[] option = new string[] { "\"dataField\"", "\"SQLType\"", "\"dataType\"" };
                    int j=0;
                    result += "{";
                    foreach(var pro in r.Values)
                    {
                        string optionValue = r.Values[j].ToString();
                        if(j>0)optionValue=optionValue.ToLower();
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
            List <T> result = new List<T>();
            Dictionary<int,string> sort = new Dictionary<int, string>();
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
            foreach (DevExpress.Xpo.DB.SelectStatementResultRow r in data.ResultSet[1].Rows)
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
                        value = value==null?null:value.ToString();
                    else if (pro.PropertyType == typeof(bool))
                        value = Convert.ToBoolean(value);
                    else if(pro.PropertyType == typeof(int[]))
                    {
                        value = value==null?null:value.ToString().ToIntArray();
                    }
                    entity.SetPropertyValue(pro.Name, value);
                }
                result.Add(entity);row++;
            }
            return result;
        }
        static public T CastTo<T>(this object obj)where T: class
        {
            T entity = (T)Activator.CreateInstance(typeof(T));
            foreach(var pro in entity.GetType().GetProperties())
            {
                if (obj.GetType().GetProperties().AsEnumerable().Where(x => x.Name == pro.Name).Any())
                {
                    object value = obj.GetPropertyValue(pro.Name);
                    if (pro.PropertyType == typeof(string))
                        value = value == null ? null : value.ToString();
                    else if (pro.PropertyType == typeof(bool))
                        value = Convert.ToBoolean(value);

                    entity.SetPropertyValue(pro.Name, value);
                }
            }    
            return entity;
        }
        static void SetPropertyValue(this object obj, string propName, object value)
        {
            obj.GetType().GetProperty(propName).SetValue(obj, value, null);
        }
        static object GetPropertyValue(this object obj,string proName)
        {
            return obj.GetType().GetProperty(proName).GetValue(obj);
        }
        public static string[] ToStringArray( this string str,int quizType)
        {
            List<string> list = new List<string>();

            switch (quizType)
            {
                case (int)QuizType.MotLuaChon:
                case (int)QuizType.NhieuLuaChon:
                    list = str.Split('╥').ToList();
                    return list.ToArray();
                case (int)QuizType.GhepNoi:
                    return new string[1] { "TraLoi1╥TraLoi5ßTraLoi2╥TraLoi6ßTraLoi3╥TraLoi7ßTraLoi4╥TraLoi8" };
                case (int)QuizType.SapXep: return new string[1] {str};
                case (int)QuizType.DragWord: return new string[1] {str};
            }
            return new string[1];
        }
        private static int[] ToIntArray (this string str){
            string[] array = str.Split(',');
            List<int> result=new List<int>();
            foreach(string s in array)
            {
                result.Add(Convert.ToInt32(s));
            }
            return result.ToArray();
        }
    }
    public static class Setting
    {
        public const string GoogleRecaptchaSecretKey = "6LfVM74nAAAAAOrwOU_qrMMJw9vTCSYghx10A9SQ";
        public const string GoogleRecaptchaSiteKey = "6LfVM74nAAAAAA-FusKCRNIwmRKoOtsGdexkbap1";
        public const string GetImagePath = "/Images_Store/";
        public const string ImageBaiHoc = "/Images_BaiHoc/";
        public static readonly string[] ImageExtensions = { ".jpg", ".jpeg", ".jpe", ".png",".webp" };
        public static bool Debug = false;
        public const string ftpUrl = "ftp://103.28.36.192/";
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

            string url = Setting.ftpUrl+Setting.GetImagePath + fileNameToSave;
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
        #endregion
    }
    public static class Extention
    {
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
            if(ob == null) return -1;
            return Convert.ToInt16(ob);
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
    }
    public class BagError
    {
        public BagError() { _error = false;_message = ""; }
        public bool _error { get; set; }
        public string _message { get; set; }
    }
}
