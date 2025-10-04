using System.Collections.Generic;
using System.Text;
using System.Web;
using System.Web.Mvc;

namespace VFCode
{
    public static class BTModalHepler
    {
        private static string backdrop = "false";
        public static string Backdrop { get { return backdrop; } set { backdrop = value; } }
        public static bool lg { get; set; }
        public static bool sm { get; set; }
        public static bool ok_Buton { get; set; }
        public static string ok_Caption { get; set; }
        public static string onClickOkButton { get; set; }
        public static IHtmlString BTModal(this HtmlHelper htmlHelper, string id, string title, string content, bool class_Outline)
        {
            StringBuilder stringBuilder = new StringBuilder();

            TagBuilder modalDialog = new TagBuilder("div");
            modalDialog.Attributes.Add("class", "modal-dialog" + (lg == true ? " modal-lg" : sm == true ? " modal-sm" : ""));
            modalDialog.Attributes.Add("role", "document");


            TagBuilder modalContent = new TagBuilder("div");
            modalContent.Attributes.Add("class", "modal-content");

            TagBuilder modalHeader = new TagBuilder("div");
            modalHeader.Attributes.Add("class", "modal-header");
            modalHeader.InnerHtml = new TagBuilder("h5") { InnerHtml = title, Attributes = { new KeyValuePair<string, string>("class", "modal-title") } }.ToString();

            TagBuilder modalBody = new TagBuilder("div");
            modalBody.Attributes.Add("class", "modal-body");
            modalBody.InnerHtml = content;

            TagBuilder modalFooter = new TagBuilder("div");
            modalFooter.Attributes.Add("class", "modal-footer");

            TagBuilder cancelButton = new TagBuilder("button");
            if (!class_Outline)
                cancelButton.Attributes.Add("class", "btn btn-secondary");
            else
                cancelButton.Attributes.Add("class", "btn btn-outline-secondary");
            cancelButton.Attributes.Add("data-dismiss", "modal");
            cancelButton.Attributes.Add("id", "VFcancelButton");
            cancelButton.SetInnerText("Đóng");

            TagBuilder okButton = new TagBuilder("button");
            if (!class_Outline)
                okButton.Attributes.Add("class", "btn btn-primary");
            else
                okButton.Attributes.Add("class", "btn btn-outline-primary");
            okButton.SetInnerText(string.IsNullOrEmpty(ok_Caption) ? "OK" : ok_Caption);

            TagBuilder h5 = new TagBuilder("h5");
            h5.Attributes.Add("class", "modal-title");

            var mvcHtmlString = new TagBuilder("div")
            {
                Attributes =
                {
                    new KeyValuePair<string, string>("class", "modal show fade"),
                    new KeyValuePair<string, string>("id", id),
                },

            };
            if (!string.IsNullOrEmpty(backdrop)) if (backdrop == "static") mvcHtmlString.Attributes.Add("data-backdrop", backdrop);

            if (ok_Buton && !string.IsNullOrEmpty(onClickOkButton))
            {
                okButton.Attributes.Add("onClick", onClickOkButton);
            }
            modalFooter.InnerHtml = cancelButton.ToString() + (ok_Buton == true ? okButton.ToString() : "");


            modalContent.InnerHtml = modalHeader.ToString() + modalBody.ToString() + modalFooter.ToString();
            modalDialog.InnerHtml = modalContent.ToString();
            mvcHtmlString.InnerHtml = modalDialog.ToString();

            var renderedCaptcha = mvcHtmlString.ToString(TagRenderMode.Normal);

            return MvcHtmlString.Create($"{renderedCaptcha}");
        }
        public static IHtmlString BTModal(this HtmlHelper htmlHelper, string id, string content, bool class_Outline)
        {
            return htmlHelper.BTModal(id, "ItExam.online", content, class_Outline);
        }
        public static IHtmlString BTModal(this HtmlHelper htmlHelper, string id, string title, string content)
        {
            return htmlHelper.BTModal(id, title, content, false);
        }
        public static IHtmlString BTModal(this HtmlHelper htmlHelper, string id, string content)
        {
            return htmlHelper.BTModal(id, "ItExam.online", content, false);
        }
        public static IHtmlString BTModal(this HtmlHelper htmlHelper, string id, string title, MvcHtmlString content, bool class_Outline)
        {
            StringBuilder stringBuilder = new StringBuilder();

            TagBuilder modalDialog = new TagBuilder("div");
            modalDialog.Attributes.Add("class", "modal-dialog");
            modalDialog.Attributes.Add("role", "document");

            TagBuilder modalContent = new TagBuilder("div");
            modalContent.Attributes.Add("class", "modal-content");

            TagBuilder modalHeader = new TagBuilder("div");
            modalHeader.Attributes.Add("class", "modal-header");
            modalHeader.InnerHtml = new TagBuilder("h5") { InnerHtml = title }.ToString();

            TagBuilder modalBody = new TagBuilder("div");
            modalBody.Attributes.Add("class", "modal-body");
            modalBody.InnerHtml = content.ToHtmlString();

            TagBuilder modalFooter = new TagBuilder("div");
            modalFooter.Attributes.Add("class", "modal-footer");

            TagBuilder cancelButton = new TagBuilder("button");
            if (!class_Outline)
                cancelButton.Attributes.Add("class", "btn btn-secondary");
            else
                cancelButton.Attributes.Add("class", "btn btn-outline-secondary");

            TagBuilder okButton = new TagBuilder("button");
            if (!class_Outline)
                okButton.Attributes.Add("class", "btn btn-primary");
            else
                okButton.Attributes.Add("class", "btn btn-outline-primary");

            TagBuilder h5 = new TagBuilder("h5");
            h5.Attributes.Add("class", "modal-title");

            var mvcHtmlString = new TagBuilder("div")
            {
                Attributes =
                {
                    new KeyValuePair<string, string>("class", "modal fade"),
                    new KeyValuePair<string, string>("role", "dialog"),
                    new KeyValuePair<string, string>("aria-hidden", "true"),
                    new KeyValuePair<string, string>("id", id),
                },

            };


            modalFooter.InnerHtml = cancelButton.ToString() + okButton.ToString();


            modalDialog.InnerHtml = modalHeader.ToString() + modalBody.ToString() + modalFooter.ToString();
            mvcHtmlString.InnerHtml = modalDialog.ToString();

            const string googleCaptchaScript = "<script src='https://www.google.com/recaptcha/api.js' async defer></script>";
            var renderedCaptcha = mvcHtmlString.ToString(TagRenderMode.Normal);

            return MvcHtmlString.Create($"{googleCaptchaScript}{renderedCaptcha}");
        }
        public static IHtmlString BTModal(this HtmlHelper htmlHelper, string id, MvcHtmlString content, bool class_Outline)
        {
            return htmlHelper.BTModal(id, "ItExam.online", content.ToHtmlString(), class_Outline);
        }
        public static IHtmlString BTModal(this HtmlHelper htmlHelper, string id, string title, MvcHtmlString content)
        {
            return htmlHelper.BTModal(id, title, content.ToHtmlString(), false);
        }
        public static IHtmlString BTModal(this HtmlHelper htmlHelper, string id, MvcHtmlString content)
        {
            return htmlHelper.BTModal(id, "ItExam.online", content.ToHtmlString(), false);
        }
    }
}