using DevExpress.Spreadsheet.Charts;
using DevExpress.Web;
using DevExtreme.AspNet.Mvc.Builders.DataSources;
using ImageProcessor.Processors;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;
using System;
using System.ComponentModel;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web.Mvc;

namespace TracNghiemHocSinh.VFCode
{
    public static class ImgToWebp
    {
        private static string pathThubmnail = Setting.ImageBaiHoc + "Thumb/";
        public static FileContentResult ConvertToWebP(this FileManagerFileUploadEventArgs imgUpload)
        {
            using (Stream fileContent = imgUpload.InputStream)
            {
                using (SixLabors.ImageSharp.Image img = SixLabors.ImageSharp.Image.Load(stream: fileContent))
                {
                    using (MemoryStream outputStream = new MemoryStream())
                    {
                        img.Save(outputStream, new WebpEncoder()
                        {
                            Quality = 100,
                            NearLossless = true
                        });

                        return new FileContentResult(outputStream.ToArray(), "image/webp");
                        //return outputStream;
                    }
                }
            }
        }
        public static FileContentResult ConvertToWebP(this FileManagerFileUploadEventArgs imgUpload,int quanlity,bool nearLossless)
        {
            using (Stream fileContent = imgUpload.InputStream)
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
        public static void GeneralThumb(this FileManagerFileUploadEventArgs file) //đang lỗi
        {
            string path = pathThubmnail + Path.GetFileNameWithoutExtension(file.FileName)+".png";
            using(Stream inputStream = file.InputStream)
            {
                System.Drawing.Image imgUpload = System.Drawing.Image.FromStream(inputStream);
                System.Drawing.Image imgThumb = imgUpload.GetThumbnailImage(70, 70, null, IntPtr.Zero);
                //System.Drawing.Bitmap bitmap = new System.Drawing.Bitmap(imgThumb);
                imgThumb.Save(path);
                imgUpload.Dispose();
                imgThumb.Dispose();
                //bitmap.Dispose();
                GC.Collect();
            }    
            
        }
    }
}