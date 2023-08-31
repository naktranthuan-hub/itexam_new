using Microsoft.AspNet.SignalR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Http;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;
using Microsoft.Owin;
using Owin;
using Microsoft.AspNet.SignalR.Client;

[assembly: OwinStartup(typeof(TracNghiemHocSinh.Startup))]
namespace TracNghiemHocSinh
{
    public class Startup
    {
        public void Configuration(IAppBuilder app)
        {
            app.MapSignalR();
        }
    }
}

namespace TracNghiemHocSinh {

    public class MvcApplication : HttpApplication {
        protected void Application_Start() {

            AreaRegistration.RegisterAllAreas();
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            GlobalConfiguration.Configure(WebApiConfig.Register);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);
            DevExtremeBundleConfig.RegisterBundles(BundleTable.Bundles);
            ConnectDB();
        }
        public void ConnectDB()
        {
            dbTracNghiem.ConnectionHelper.Connect(DevExpress.Xpo.DB.AutoCreateOption.SchemaAlreadyExists, true);
        }
    }
    public class MyHub : Hub
    {
        public void Send(string message)
        {
            Clients.All.SendAsync(message);
        }
    }
}

