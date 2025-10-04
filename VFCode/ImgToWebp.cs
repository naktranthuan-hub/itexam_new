using DevExpress.Web;
using SixLabors.ImageSharp.Formats.Webp;
using System.IO;
using System.Web.Mvc;

namespace TracNghiemHocSinh.VFCode
{
    public static class ImgToWebp
    {
        public static FileContentResult ConvertToWebP(this FileSavingEventArgs imgUpload, int quanlity, bool nearLossless)
        {
            using (Stream fileContent = imgUpload.UploadedFile.FileContent)
            {
                using (SixLabors.ImageSharp.Image img = SixLabors.ImageSharp.Image.Load(stream: fileContent))
                {
                    using (MemoryStream outputStream = new MemoryStream())
                    {
                        img.Save(outputStream, new WebpEncoder()
                        {
                            Quality = quanlity,
                            NearLossless = nearLossless
                        });

                        return new FileContentResult(outputStream.ToArray(), "image/webp");
                        //return outputStream;
                    }
                }
            }
        }
    }
}