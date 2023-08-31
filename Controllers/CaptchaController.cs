using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Web.Mvc;
using System.Web.WebPages;
using TracNghiemHocSinh;

public class CaptchaController : Controller
{
    public ActionResult GenerateCaptcha()
    {
        // Tạo một hình ảnh mới với kích thước 200x100 pixel và định dạng 24-bit BGR.
        using (Bitmap image = new Bitmap(200, 100, PixelFormat.Format24bppRgb))
        {
            // Tạo một đối tượng đồ họa từ hình ảnh mới.
            using (Graphics graphics = Graphics.FromImage(image))
            {
                // Thiết lập màu nền cho hình ảnh.
                graphics.Clear(Color.White);

                // Tạo một chuỗi ngẫu nhiên với các ký tự.
                string randomString = GenerateRandomString();

                // Vẽ chuỗi ngẫu nhiên lên hình ảnh.
                Font font = new Font("Arial", 20, FontStyle.Bold);
                SolidBrush brush = new SolidBrush(Color.Black);
                graphics.DrawString(randomString, font, brush, new PointF(10, 40));

                // Lưu hình ảnh vào một luồng bộ nhớ.
                MemoryStream memoryStream = new MemoryStream();
                image.Save(memoryStream, ImageFormat.Jpeg);
                var result = new
                {
                    img = "data:image/jpeg;base64," + Convert.ToBase64String(memoryStream.GetBuffer()),
                    value = randomString.Encrypt()
                };

                // Trả về hình ảnh dưới dạng file JPEG.
                return Json(result, JsonRequestBehavior.AllowGet);
            }
        }
    }
    public ActionResult GenerateCaptchav2()
    {
        // Đường dẫn đến font tải lên
        string fontPath = Server.MapPath("~/Content/Ayuma2yk.ttf");
        // Tạo một hình ảnh mới với kích thước 200x100 pixel và định dạng 24-bit BGR.
        using (Bitmap image = new Bitmap(200, 100, PixelFormat.Format24bppRgb))
        {
            // Tạo một đối tượng đồ họa từ hình ảnh mới.
            using (Graphics graphics = Graphics.FromImage(image))
            {
                // Thiết lập màu nền cho hình ảnh.
                graphics.Clear(Color.White);

                // Tạo một chuỗi ngẫu nhiên với các ký tự.
                string randomString = GenerateRandomString();
                // Tải font từ tệp tin
                PrivateFontCollection fontCollection = new PrivateFontCollection();
                fontCollection.AddFontFile(fontPath);
                FontFamily fontFamily = fontCollection.Families[0];

                // Vẽ chuỗi ngẫu nhiên lên hình ảnh.
                Font font = new Font(fontFamily, 40, FontStyle.Bold);
                SolidBrush brush = new SolidBrush(Color.Black);
                graphics.DrawString(randomString, font, brush, new PointF(10, 40));

                // Lưu hình ảnh vào một luồng bộ nhớ.
                MemoryStream memoryStream = new MemoryStream();
                image.Save(memoryStream, ImageFormat.Jpeg);
                var result = new
                {
                    img = "data:image/jpeg;base64," + Convert.ToBase64String(memoryStream.GetBuffer()),
                    value = randomString.Encrypt()
                };

                // Trả về hình ảnh dưới dạng file JPEG.
                return Json(result, JsonRequestBehavior.AllowGet);
            }
        }
    }
    public ActionResult CheckCaptcha(string checkVal, string encryptVal)
    {
        if (checkVal == null || checkVal.IsEmpty()) { return Json(false, JsonRequestBehavior.AllowGet); }
        if (checkVal.Encrypt() == encryptVal) return Json(true, JsonRequestBehavior.AllowGet);
        return Json(false, JsonRequestBehavior.AllowGet);
    }

    private string GenerateRandomString()
    {
        // Các ký tự được sử dụng trong chuỗi ngẫu nhiên.
        const string characters = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

        // Tạo một chuỗi ngẫu nhiên có độ dài 6 ký tự.
        Random random = new Random();
        char[] result = new char[6];
        for (int i = 0; i < 6; i++)
        {
            result[i] = characters[random.Next(characters.Length)];
        }


        return new string(result);
    }
    private string GenerateRandomStringv2()
    {
        // Các ký tự được sử dụng trong chuỗi ngẫu nhiên.
        const string characters = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

        // Tạo một chuỗi ngẫu nhiên có độ dài 6 ký tự.
        Random random = new Random();
        char[] result = new char[12]; // Double the length to accommodate the double strikethrough
        for (int i = 0; i < 6; i++)
        {
            char randomChar = characters[random.Next(characters.Length)];
            result[i * 2] = randomChar;
            result[i * 2 + 1] = '\u0335'; // Add double strikethrough Unicode character
        }

        return new string(result);
    }
}
