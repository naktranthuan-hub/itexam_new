using DevExpress.Web;
using DevExpress.Web.ASPxHtmlEditor;
using DevExpress.Web.Mvc;
using DevExpress.Xpo;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Processing;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Web.UI.WebControls;
using TracNghiemHocSinh.dbTracNghiem;
using TracNghiemHocSinh.VFCode;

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
        [CustomAuth("gv", "totruong")]
        [HttpGet]
        public async Task<ActionResult> Create(int BaiHocId = 0, bool show = false)
        { //show dùng để hiển thị hoặc không thông báo đã tạo thành công bài học
            ViewBag.Show = show;
            ViewBag.ChuDe = unit.Query<tblChuDe>().Where(x => x.MaTruong == AuthHelper.GetLoggedInUserInfo().MaTruong).Select(x => new SelectListItem
            {
                Text = x.TenChuDe.ToString() + " - " + x.NoiDung.ToString(),
                Value = x.ChuDeId.ToString(),
            }).ToList();

            int cap = unit.Query<tblDSTruongTHCS>().SingleOrDefault(y => y.MaTruong == AuthHelper.GetLoggedInUserInfo().MaTruong).Cap;
            ViewBag.Khoi = unit.Query<tblKhoi>().Where(x => x.Cap == cap).Select(x =>
            new SelectListItem
            {
                Text = x.Khoi.ToString(),
                Value = x.Khoi.ToString()
            }).ToList();
            if (BaiHocId != 0)
            {
                tblBaiHoc baiHoc = await unit.Query<tblBaiHoc>().SingleOrDefaultAsync(x => x.BaiHocId == BaiHocId);

                return View(baiHoc);
            }

            return View(new tblBaiHoc(unit));
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Create(int BaiHocId, string TieuDe, string TieuDeImage, string ChuDeId, string KhoiId)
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
            baiHoc.ChuDeId = await unit.Query<tblChuDe>().SingleOrDefaultAsync(x => x.ChuDeId.ToString() == ChuDeId);
            baiHoc.KhoiId = await unit.Query<tblKhoi>().SingleOrDefaultAsync(x => x.KhoiId.ToString() == KhoiId);
            baiHoc.TieuDe = TieuDe;
            baiHoc.NoiDung = html;
            baiHoc.Tags = tags;
            baiHoc.Owner = AuthHelper.GetLoggedInUserInfo().HoTen + '-' + AuthHelper.GetLoggedInUserInfo().MaTruong;
            baiHoc.Show = true;
            baiHoc.TieuDeImage = TieuDeImage;

            unit.Save(baiHoc);
            await unit.CommitChangesAsync();

            return RedirectToAction("Create", new { BaiHocId = BaiHocId, show = true });
            //}
        }
        /// <summary>
        /// View htmleditor của NoiDung
        /// </summary>
        /// <param name="htmlString"></param>
        /// <returns></returns>
        public ActionResult HtmlEditorPartial(string htmlString)
        {
            return PartialView("HtmlEditorPartial", htmlString);
        }

        /// <summary>
        /// Xử lý khi người dùng upload dữ liệu từ Computer
        /// </summary>
        /// <returns></returns>
        public ActionResult HtmlEditorPartialImageUpload()
        {
            FileSavingEventHandler onFileSaving = (s, e) =>
            {
                using (Stream fileContent = e.UploadedFile.FileContent)
                {
                    string path = Server.MapPath(Setting.ImageBaiHoc + "Thumb/" + Path.GetFileNameWithoutExtension(e.UploadedFile.FileName) + ".png");

                    using (SixLabors.ImageSharp.Image imgUpload = SixLabors.ImageSharp.Image.Load(fileContent))
                    {
                        imgUpload.Mutate(x => x.Resize(new ResizeOptions()
                        {
                            Size = new SixLabors.ImageSharp.Size(70, 70),
                            Mode = ResizeMode.BoxPad,
                            PadColor = SixLabors.ImageSharp.Color.Transparent,
                        }));
                        using (Stream imgThumbStream = new MemoryStream())
                        {
                            imgUpload.Save(imgThumbStream, new PngEncoder());
                            using (System.Drawing.Image imgUploadPng = System.Drawing.Image.FromStream(imgThumbStream))
                            {
                                imgUploadPng.Save(path);
                            }
                        }
                    }

                    var fileContentResult = e.ConvertToWebP(100, true);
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
            };
            HtmlEditorExtension.SaveUploadedFile(BaiHocControllerHtmlEditorSettings.FileSaveSettings, BaiHocControllerHtmlEditorSettings.ImageUploadValidationSettings, onFileSaving);
            //HtmlEditorExtension.SaveUploadedFile(BaiHocControllerHtmlEditorSettings.FileSaveSettings, BaiHocControllerHtmlEditorSettings.ImageUploadValidationSettings);
            return null;
        }
        /// <summary>
        /// get Image từ file người dùng đưa lên
        /// </summary>
        /// <param name="stream"></param>
        /// <param name="maxWidth"></param>
        /// <param name="maxHeight"></param>
        /// <param name="originalFormat"></param>
        /// <returns></returns>
        System.Drawing.Image GetImageToSave(Stream stream, out ImageFormat originalFormat)
        {
            System.Drawing.Image uploadedImage = System.Drawing.Image.FromStream(stream);
            originalFormat = uploadedImage.RawFormat;
            return uploadedImage;
        }
        #region Xử lý dữ liệu cho field tieudeImage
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
            string path = Server.MapPath(Setting.ImageBaiHoc + "Thumb/" + file.FileName);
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
        #endregion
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
        static HtmlEditorFileSaveSettings fileSaveSettings;
        public static HtmlEditorFileSaveSettings FileSaveSettings
        {
            get
            {
                if (fileSaveSettings == null)
                {
                    fileSaveSettings = new HtmlEditorFileSaveSettings();
                    fileSaveSettings.FileSystemSettings.UploadFolder = ImageUploadDirectory;
                    fileSaveSettings.Storage = UploadFileStorageType.FileSystem;
                }
                return fileSaveSettings;
            }
        }
        static DevExpress.Web.Mvc.MVCxHtmlEditorImageSelectorSettings imageSelectorSettings;

        public static DevExpress.Web.Mvc.MVCxHtmlEditorImageSelectorSettings ImageSelectorSettings
        {
            get
            {
                if (imageSelectorSettings == null)
                {
                    imageSelectorSettings = new DevExpress.Web.Mvc.MVCxHtmlEditorImageSelectorSettings(null);
                    imageSelectorSettings.CommonSettings.RootFolder = ImageUploadDirectory;
                    imageSelectorSettings.CommonSettings.ThumbnailFolder = ImageSelectorThumbnailDirectory;
                    imageSelectorSettings.CommonSettings.AllowedFileExtensions = Setting.ImageExtensions;
                    imageSelectorSettings.CustomThumbnail = customThumbnail;
                    imageSelectorSettings.FileListSettings.ThumbnailsViewSettings.Assign(ThumbSettings);
                    imageSelectorSettings.ItemDeleting = itemDeleting;
                }
                return imageSelectorSettings;
            }
        }

        private static void itemDeleting(object source, FileManagerItemDeleteEventArgs e)
        {
            string path = Path.Combine(Setting.ImageBaiHoc + "Thumb/" + Path.GetFileNameWithoutExtension(e.Item.Name) + ".png");
            string serverpath = HttpContext.Current.Server.MapPath(path);
            if (Path.GetExtension(e.Item.FullName) == ".webp")
                if (System.IO.File.Exists(serverpath))
                {
                    File.Delete(serverpath);
                }
        }

        private static void customThumbnail(object source, FileManagerThumbnailCreateEventArgs e)
        {
            string path = Path.Combine(Setting.ImageBaiHoc + "Thumb/" + Path.GetFileNameWithoutExtension(e.Item.Name) + ".png");
            string serverpath = HttpContext.Current.Server.MapPath(path);
            if (Path.GetExtension(e.Item.FullName) == ".webp")
                if (System.IO.File.Exists(serverpath))
                {
                    e.ThumbnailImage.Url = path;
                }
        }
        static FileManagerFileListThumbnailsViewSettings thumbSettings;
        public static FileManagerFileListThumbnailsViewSettings ThumbSettings
        {
            get
            {
                if (thumbSettings == null)
                {
                    thumbSettings = new FileManagerFileListThumbnailsViewSettings(null);
                    thumbSettings.ThumbnailWidth = 70;
                    thumbSettings.ThumbnailHeight = 70;
                }
                return thumbSettings;
            }
        }
    }
}