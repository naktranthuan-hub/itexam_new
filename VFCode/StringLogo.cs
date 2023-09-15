using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace VFCode
{
    public static class StringLogo
    {
        public static IHtmlString WriteLogo(this HtmlHelper htmlHelper)
        {
            string s = string.Empty;
            s = "<em>It</em><span>Exam</span><em>.online</em>";
            return MvcHtmlString.Create($"{s}");
        }
        public static IHtmlString WriteCSS(this HtmlHelper htmlHelper)
        {
            string s = string.Empty;
            s = "<style>" +
                ".logo em:first-child, em:last-child{" +
                "color:rgb(3, 164, 237);" +
                "}" +
                ".logo span{" +
                "color:rgb(254, 63, 64);" +
                "}" +
                ".logo em, .logo span {" +
                "font-style: unset;" +
                "font-weight: bold;" +
                "font-family: \"Cambria\";" +
                "}" +
                "</style>";
            return MvcHtmlString.Create($"{s}");
        }
    }
}