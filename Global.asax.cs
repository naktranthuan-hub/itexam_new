using Hangfire;
using Hangfire.SqlServer;
using Microsoft.AspNet.SignalR;
using Microsoft.Owin;
using Owin;
using System;
using System.Collections.Generic;
using System.Web;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;
using TracNghiemHocSinh.Code;

[assembly: OwinStartup(typeof(TracNghiemHocSinh.Startup))]
namespace TracNghiemHocSinh
{
    public class Startup
    {
        private BackgroundJobServer _hangfireServer; // Lưu instance của worker
        private IEnumerable<IDisposable> GetHangfireServers()
        {
            string strConnect = string.Format("Server = {0}; Database = {1}; User Id = {2}; Password = {3};", "103.28.36.192",
                "nhtuymh5_itexam_hangfire", "nhtuymh5_itexam_hangfire", "L?n885ni3");
            Hangfire.GlobalConfiguration.Configuration
                .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
                .UseSimpleAssemblyNameTypeSerializer()
                .UseRecommendedSerializerSettings()
                .UseSqlServerStorage(strConnect);
            _hangfireServer = new BackgroundJobServer(); // Lưu instance
            yield return _hangfireServer;
        }
        public void Configuration(IAppBuilder app)
        {
            app.MapSignalR();
            app.UseHangfireAspNet(GetHangfireServers);
            app.UseHangfireDashboard("/hangfire");

            // Đường dẫn đến file từ điển (đảm bảo file này tồn tại trong dự án hoặc đường dẫn chính xác)
            string dictionaryPath = "dictionary.txt";

            WordValidator.LoadDictionary(dictionaryPath);

            // Khi ứng dụng tắt, tự động dispose Hangfire Server
            AppDomain.CurrentDomain.ProcessExit += (sender, args) =>
            {
                _hangfireServer?.Dispose();
            };
        }
    }
}

namespace TracNghiemHocSinh
{

    public class MvcApplication : HttpApplication
    {
        string clientSecret = "TZX8Q~ILs0dddvgF6dXwRV_I4VVne31k5lwGzc7B";
        string clientId = "885e1e4c-e7c1-4c0b-a7d0-6d7e42ca0169";
        protected void Application_Start()
        {

            AreaRegistration.RegisterAllAreas();
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            System.Web.Http.GlobalConfiguration.Configure(WebApiConfig.Register);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);
            DevExtremeBundleConfig.RegisterBundles(BundleTable.Bundles);
            ConnectDB();
            DevExpress.Web.AccountManager.RegisterOneDrive(
                name: "OpenOfficeFileAPI", // Tên tài khoản tùy chỉnh
                clientId: clientId,      // Client ID từ Azure
                clientSecret: clientSecret // Client Secret từ Azure
            );
        }
        public void ConnectDB()
        {
            dbTracNghiem.ConnectionHelper.Connect(DevExpress.Xpo.DB.AutoCreateOption.SchemaAlreadyExists, true);
        }
    }
    public class chatHub : Hub
    {
        //Hub dùng để gửi thông tin về mã kỳ kiểm tra đến tất cả client
        //Tìm cách xử lý lọc lại không gửi đến tất cả mà sẽ theo lớp
        public void Send(string message)
        {
            Clients.All.SendAsync(message);
        }
    }
}

