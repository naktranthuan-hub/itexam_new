using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Hosting;
using System.Web.Mvc;
using System.Web.UI.WebControls;
using System.Xml.Linq;

namespace TracNghiemHocSinh.Controllers
{
    public class CustomValidController : Controller
    {
        #region Check email
        [HttpPost]
        public JsonResult CheckEmailValid(string email)
        {
            //Logic to check email exsits
            //get emails address

            return Json(IsValidEmail(email) && !IsBlock(email) && CheckEmailExists(email));
        }
        private bool IsBlock(string email)
        {
            List<string> emails = new List<string>();
            // Get the full path to the XML file
            string filePath = HostingEnvironment.MapPath("~/App_Data/BlockEmail.xml");

            // Load the XML file
            XDocument xmlDoc = XDocument.Load(filePath);
            // Query the XML
            emails = xmlDoc.Descendants("User")
                                 .Where(x => (bool)x.Attribute("Block") == true)
                                 .Select(x =>
                                     (string)x.Attribute("Email")
                                 ).ToList();
            return emails.Contains(email);
        }
        private bool IsValidEmail(string email)
        {
            string pattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
            return Regex.IsMatch(email, pattern);
        }
        private bool CheckEmailExists(string email)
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
                    return false;
                }
                quitConnection(client);
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return false;
            }
        }
        private void quitConnection(TcpClient client, string CRLF = "\r\n")
        {
            byte[] dataBuffer;
            NetworkStream netStream = client.GetStream();
            /* QUITE CONNECTION */
            dataBuffer = BytesFromString("QUITE" + CRLF);
            netStream.Write(dataBuffer, 0, dataBuffer.Length);
            client.Close();
        }
        private byte[] BytesFromString(string str)
        {
            return Encoding.ASCII.GetBytes(str);
        }

        private int GetResponseCode(string ResponseString)
        {
            return int.Parse(ResponseString.Substring(0, 3));
        }
        #endregion
    }
}