using DevExpress.Web;
using DevExpress.Web.ASPxHtmlEditor;
using DevExpress.Web.Mvc;
using DevExpress.Xpo;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using TracNghiemHocSinh.dbTracNghiem;
using TracNghiemHocSinh.VFCode;
using VFCode;

namespace TracNghiemHocSinh.Areas.QuanTri.Controllers
{
    public class QTBaiHocController : Controller
    {
        private UnitOfWork unit = new UnitOfWork();
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                unit.Dispose();
            }
            base.Dispose(disposing);
        }
        // GET: QuanTri/QTBaiHoc
        public ActionResult Index()
        {
            return View();
        }
        [HttpGet]
        public async Task<ActionResult> Create(int BaiHocId = 0,bool show=false)
        { //show dùng để hiển thị hoặc không thông báo đã tạo thành công bài học
            ViewBag.Show = show;
            if (BaiHocId != 0)
            {
                    tblBaiHoc baiHoc = await unit.Query<tblBaiHoc>().SingleOrDefaultAsync(x => x.BaiHocId == BaiHocId);
                    return View(baiHoc);
            }
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Create(int BaiHocId, string TieuDe,string TieuDeImage)
        {
            ASPxHtmlEditorHtmlEditingSettings editingSettings = new ASPxHtmlEditorHtmlEditingSettings();
            editingSettings.AllowYouTubeVideoIFrames = true;
            editingSettings.AllowFormElements = true;
            string html = HtmlEditorExtension.GetHtml(nameof(tblBaiHoc.NoiDung), editingSettings);
            string tags = "";
            //TieuDe = "";
            if (TieuDe.Length <= 0)
            {
                ModelState.AddModelError("TieuDe", "Nhập tiêu đề");
            }
            if (html.Length <= 0)
            {
                ModelState.AddModelError("NoiDung", "Nhập nội dung");
            }
            if (!ModelState.IsValid) { return View(); }
            //using (UnitOfWork unit = new UnitOfWork())
            //{
                tblBaiHoc baiHoc;
                if (BaiHocId == 0)
                {
                    baiHoc = new tblBaiHoc(unit);
                    baiHoc.CreateTime = DateTime.Now;
                    baiHoc.ModifyTime = baiHoc.CreateTime;
                }
                else
                {
                    baiHoc = await unit.Query<tblBaiHoc>().SingleOrDefaultAsync(x => x.BaiHocId == BaiHocId);
                    baiHoc.ModifyTime = DateTime.Now;
                }

                baiHoc.TieuDe = TieuDe;
                baiHoc.NoiDung = html;
                baiHoc.Tags = tags;
                baiHoc.Owner = "GV NAK";
                baiHoc.Show = true;
                baiHoc.TieuDeImage = TieuDeImage;
                
                unit.Save(baiHoc);
                await unit.CommitChangesAsync();

                return RedirectToAction("Create", new {BaiHocId=BaiHocId, show = true });
            //}
        }
        [HttpPut]
        public ActionResult Update(string TieuDe, string TieuDeImage)
        {
            string html = HtmlEditorExtension.GetHtml(nameof(tblBaiHoc.NoiDung));
            return null;
        }
        public ActionResult HtmlEditorPartial(string htmlString)
        {
            return PartialView("HtmlEditorPartial",htmlString);
        }
        //=====================   Image upload                       ==========================
        public ActionResult HtmlEditorPartialImageSelectorUpload()
        {
            FileSavingEventHandler onFileSaving = (s, e) => {
                using (Stream fileContent = e.UploadedFile.FileContent)
                {
                    ImageFormat imageFormat = null;
                    using (Image image = GetImageToSave(fileContent, maxWidth, maxHeight, out imageFormat))
                    {
                        if (!string.IsNullOrEmpty(watermarkText))
                            PhotoUtils.DrawWatermarkText(image, watermarkText);
                        MemoryStream memoryStream = new MemoryStream();
                        image.Save(memoryStream, imageFormat);

                        e.OutputStream = memoryStream;
                        if (!string.IsNullOrEmpty(fileNamePrefix))
                            e.FileName = string.Format("{0}_{1}", fileNamePrefix, e.FileName);
                    }
                }
            };
            HtmlEditorExtension.SaveUploadedImage("NoiDung", BaiHocControllerHtmlEditorSettings.ImageSelectorSettings);
            return null;
        }
        Image GetImageToSave(Stream stream, int maxWidth, int maxHeight, out ImageFormat originalFormat)
        {
            Image uploadedImage = Image.FromStream(stream);
            originalFormat = uploadedImage.RawFormat;
            if (uploadedImage.Height < maxHeight && uploadedImage.Width < maxWidth)
                return uploadedImage;
            using (uploadedImage)
                return PhotoUtils.GetReducedImage(uploadedImage, maxWidth, maxHeight);
        }
        //=====================                      End Image upload                       ==========================
        public ActionResult HtmlEditorPartialImageUpload()
        {
            HtmlEditorExtension.SaveUploadedFile("NoiDung", BaiHocControllerHtmlEditorSettings.ImageUploadValidationSettings, BaiHocControllerHtmlEditorSettings.ImageUploadDirectory);
            return null;
        }

        [ValidateInput(false)]
        public ActionResult FileManagerPartial()
        {
            return PartialView("~/Areas/QuanTri/Views/QTBaiHoc/_FileManagerPartial.cshtml", QTBaiHocControllerFileManagerSettings.Model);
        }

        public FileStreamResult FileManagerPartialDownload()
        {
            return FileManagerExtension.DownloadFiles(QTBaiHocControllerFileManagerSettings.DownloadSettings, QTBaiHocControllerFileManagerSettings.Model);
        }
        [HttpPost]
        public Task<HttpResponseMessage> GeneralThumb(HttpPostedFileBase file)
        {
            string path = Server.MapPath(Setting.ImageBaiHoc + "Thumb/"+file.FileName);
            System.Drawing.Image imgUpload = System.Drawing.Image.FromStream(file.InputStream);
            System.Drawing.Image imgThumb = imgUpload.GetThumbnailImage(70, 70, null, IntPtr.Zero);
            //System.Drawing.Bitmap bitmap = new System.Drawing.Bitmap(imgThumb);
            imgThumb.Save(path);
            imgUpload.Dispose();
            imgThumb.Dispose();
            //bitmap.Dispose();
            GC.Collect();
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK));
        }
        private System.Drawing.ImageFormatConverter getImageType(HttpPostedFileBase file)
        {
            return new ImageFormatConverter();
        }
    }
    public class QTBaiHocControllerFileManagerSettings
    {
        public const string RootFolder = Setting.ImageBaiHoc;

        public static string Model { get { return RootFolder; } }
        public static DevExpress.Web.Mvc.FileManagerSettings DownloadSettings
        {
            get
            {
                var settings = new DevExpress.Web.Mvc.FileManagerSettings { Name = "TieuDeImage" };
                settings.SettingsEditing.AllowDownload = true;
                return settings;
            }
        }
    }

    public class BaiHocControllerHtmlEditorSettings
    {
        public const string ImageUploadDirectory = Setting.ImageBaiHoc;
        public const string ImageSelectorThumbnailDirectory = Setting.ImageBaiHoc + "Thumb/";

        public static DevExpress.Web.UploadControlValidationSettings ImageUploadValidationSettings = new DevExpress.Web.UploadControlValidationSettings()
        {
            AllowedFileExtensions = Setting.ImageExtensions,
            MaxFileSize = 4000000
        };

        static DevExpress.Web.Mvc.MVCxHtmlEditorImageSelectorSettings imageSelectorSettings;
        public static DevExpress.Web.Mvc.MVCxHtmlEditorImageSelectorSettings ImageSelectorSettings
        {
            get
            {
                if (imageSelectorSettings == null)
                {
                    imageSelectorSettings = new DevExpress.Web.Mvc.MVCxHtmlEditorImageSelectorSettings(null);
                    imageSelectorSettings.Enabled = true;
                    imageSelectorSettings.UploadCallbackRouteValues = new { Controller = "QTBaiHoc", Action = "HtmlEditorPartialImageSelectorUpload" };
                    imageSelectorSettings.CommonSettings.RootFolder = ImageUploadDirectory;
                    imageSelectorSettings.CommonSettings.ThumbnailFolder = ImageSelectorThumbnailDirectory;
                    imageSelectorSettings.CommonSettings.AllowedFileExtensions = Setting.ImageExtensions;
                    imageSelectorSettings.UploadSettings.Enabled = true;
                    imageSelectorSettings.EditingSettings.AllowDelete = true;
                    imageSelectorSettings.EditingSettings.AllowMove = true;
                    imageSelectorSettings.EditingSettings.AllowRename = true;
                    imageSelectorSettings.FileUploading = fileUploading;
                    imageSelectorSettings.ImageFileSaving = imageFileSaving;
                }
                return imageSelectorSettings;
            }
        }

        private static void imageFileSaving(object source, FileSavingEventArgs e)
        {
            throw new NotImplementedException();
        }

        private static void fileUploading(object source, FileManagerFileUploadEventArgs e)
        {
            try
            {
                var fileContentResult = e.ConvertToWebP(100,true);
                // Get the byte array from the FileContentResult
                byte[] fileBytes = fileContentResult.FileContents;

                if (fileBytes == null)
                {
                    throw new Exception("Không thể chuyển đổi định dạng ảnh!");
                }
                else
                {
                    // Create a MemoryStream from the byte array
                    MemoryStream stream = new MemoryStream(fileBytes);
                    e.OutputStream = stream;
                    e.FileName = System.IO.Path.GetFileNameWithoutExtension(e.FileName) + ".webp";
                }
            }
            catch (Exception ex)
            {
                e.ErrorText = ex.Message;
                e.Cancel = true;
            }
        }

        static DevExpress.Web.Mvc.MVCxHtmlEditorVideoSelectorSettings videoSelectorSettings;
        public static DevExpress.Web.Mvc.MVCxHtmlEditorVideoSelectorSettings VideoSelectorSettings
        {
            get
            {
                if (videoSelectorSettings == null)
                {
                    videoSelectorSettings = new DevExpress.Web.Mvc.MVCxHtmlEditorVideoSelectorSettings(null);
                    videoSelectorSettings.Enabled = true;
                }
                return videoSelectorSettings;
            }
        }
    }
}