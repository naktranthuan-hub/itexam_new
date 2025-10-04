using Azure.Core;
using Azure.Identity;
using Microsoft.AspNet.SignalR;
using Microsoft.Graph;
using Microsoft.Graph.Drives.Item.Items.Item.Preview;
using Microsoft.Graph.Models;
using Microsoft.Graph.Models.ODataErrors;
using Microsoft.Identity.Client;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using TracNghiemHocSinh;
using TracNghiemHocSinh.Code;
using DriveUpload = Microsoft.Graph.Drives.Item.Items.Item.CreateUploadSession;

public class SharePointHelper
{
    private const string tenantId = "fd3a56c8-5a00-4817-ac69-f1cf4c8974ea";
    private const string tenantId_bak = "fd3a56c8-5a00-4817-ac69-f1cf4c8974ea";

    private const string clientId = "93b0d5cc-6483-4715-8e9d-d1a091937c94";
    private static readonly string clientSecret = LoadXML.GetConfigValue("clientSecret_OfficeAPI", true);

    private const string clientId_bak = "3b9fc029-48ad-45e0-a0c0-bef9e26c1912";
    private const string clientSecret_bak = "S0T8Q~3ASYYCmG8dsidGrRZKT-UOQG_SIIPGvbOa";

    private static readonly Lazy<TokenCredential> _tokenCredential = new Lazy<TokenCredential>(() =>
    {
        var options = new TokenCredentialOptions { AuthorityHost = AzureAuthorityHosts.AzurePublicCloud };
        return new ClientSecretCredential(tenantId, clientId, clientSecret, options);
    });
    private IHubContext _hubContext;

    private GraphServiceClient graphClient;
    public SharePointHelper()
    {
        if (graphClient == null)
        {
            graphClient = GetGraphServiceClientLazy();
        }
        if (_hubContext == null)
        {
            try
            {
                _hubContext = GlobalHost.ConnectionManager.GetHubContext<FileUploadHub>();
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
        }
    }
    public SharePointHelper(bool forTaiLieuOnline)
    {
        if(forTaiLieuOnline == false)
        {
            _ = new SharePointHelper();
            return;
        }
        if (graphClient == null)
        {
            graphClient = GetGraphServiceClientLazy();
        }
        if (_hubContext == null)
        {
            try
            {
                _hubContext = GlobalHost.ConnectionManager.GetHubContext<FileUploadHub>();
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
        }
    }
    private GraphServiceClient GetGraphServiceClientLazy()
    {
        var scopes = new[] { "https://graph.microsoft.com/.default" };
        var graphServiceClient = new GraphServiceClient(_tokenCredential.Value, scopes);
        return graphServiceClient;
    }
    private GraphServiceClient GetGraphServiceClient()
    {
        var scopes = new[] { "https://graph.microsoft.com/.default" };
        var options = new TokenCredentialOptions { AuthorityHost = AzureAuthorityHosts.AzurePublicCloud };
        var clientSecretCredential = new ClientSecretCredential(tenantId, clientId, clientSecret, options);
        var graphServiceClient = new GraphServiceClient(clientSecretCredential, scopes);
        return graphServiceClient;
    }
    public async Task<string> GetAccessToken_bak()
    {
        var app = ConfidentialClientApplicationBuilder.Create(clientId_bak)
                    .WithClientSecret(clientSecret_bak)
                    .WithAuthority(new Uri($"https://login.microsoftonline.com/{tenantId_bak}/v2.0"))
                    .Build();

        string[] scopes = { "https://graph.microsoft.com/.default" };
        try
        {
            var result = await app.AcquireTokenForClient(scopes).ExecuteAsync().ConfigureAwait(false);
            return result.AccessToken;
        }
        catch (Exception ex)
        {
            Console.Write(ex.Message);
            return null;
        }

    }

    public async Task<string> GetAccessToken()
    {
        var app = ConfidentialClientApplicationBuilder.Create(clientId)
            .WithClientSecret(clientSecret)
            .WithAuthority(new Uri($"https://login.microsoftonline.com/{tenantId}/v2.0"))
            .Build();

        string[] scopes = { "https://graph.microsoft.com/.default" };
        var result = await app.AcquireTokenForClient(scopes).ExecuteAsync().ConfigureAwait(false);

        return result.AccessToken;
    }
    public async Task<string> GetUserId()
    {
        string userPrincipalName = "nak.tranthuan@tuyensinhthcs.edu.vn";
        return await GetUserId(userPrincipalName).ConfigureAwait(false);
    }
    public async Task<string> GetUserId(string userPrincipalName)
    {
        //var graphServiceClient = GetGraphServiceClient();
        // Sử dụng graphServiceClient để thực hiện các hoạt động
        try
        {
            var me = await graphClient.UsersWithUserPrincipalName(userPrincipalName).GetAsync().ConfigureAwait(false);
            return me.Id;
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            return null;
        }
    }
    public async Task<string> GetSiteId()
    {
        string siteName = "ExamDataOnline";
        return await GetSiteId(siteName).ConfigureAwait(false);
    }
    public async Task<string> GetSiteId(string siteName)
    {
        //var graphServiceClient = GetGraphServiceClient();
        try
        {
            // Tìm kiếm site bằng tên
            var sites = await graphClient.Sites.GetAsync().ConfigureAwait(false);
            return sites.Value.Find(x => x.DisplayName == siteName).Id;
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            return null;
        }
    }
    public async Task<(string, List<Microsoft.Graph.Models.DriveItem>)> GetFileAllExist(string path, string fileName)
    {
        return await GetFileAllExist(await GetSiteId().ConfigureAwait(false), path, fileName).ConfigureAwait(false);
    }
    public async Task<(string, List<Microsoft.Graph.Models.DriveItem>)> GetFileAllExist(string siteId, string path, string fileName)
    {
        //var graphServiceClient = GetGraphServiceClient();
        try
        {
            var drive = await graphClient.Sites[siteId].Drive.GetAsync().ConfigureAwait(false);
            var parentFolder = await graphClient.Drives[drive.Id].Root.ItemWithPath(path).GetAsync().ConfigureAwait(false);
            var files = await graphClient.Drives[drive.Id].Items[parentFolder.Id].Children.GetAsync(config =>
            {
                config.QueryParameters.Filter = $"startswith(name, '{fileName}')";
            }).ConfigureAwait(false);
            return (drive.Id, files.Value);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            return (null, null);
        }
    }
    public async Task DeleteFiles(string driveId, List<Microsoft.Graph.Models.DriveItem> files)
    {
        if (files == null) return;
        //var graphServiceClient = GetGraphServiceClient();
        foreach (var file in files)
        {
            await graphClient.Drives[driveId].Items[file.Id].DeleteAsync().ConfigureAwait(false);
        }
    }
    public async Task DeleteFiles(string path, string fileName)
    {
        var (driveId, files) = await GetFileAllExist(path, fileName).ConfigureAwait(false);
        await DeleteFiles(driveId, files).ConfigureAwait(false);
    }
    /// <summary>
    /// Xóa file với fileId
    /// </summary>
    /// <param name="fileId">fileId được lấy từ Graph Service</param>
    /// <returns></returns>
    public async Task DeleteFile(string fileId)
    {
        string siteId = await GetSiteId().ConfigureAwait(false);
        string driveId = await GetDriveId(siteId).ConfigureAwait(false);
        try
        {
            await graphClient.Drives[driveId].Items[fileId].DeleteAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
        }
    }
    public async Task<Microsoft.Graph.Models.DriveItem> UploadFile(string pathToSave, string fileName, Stream content, string contentType, string connectionId)
    {
        try
        {
            string fileSaveName = fileName;

            var uploadSessionRequestBody = new DriveUpload.CreateUploadSessionPostRequestBody
            {
                Item = new DriveItemUploadableProperties
                {
                    AdditionalData = new Dictionary<string, object>
                    {
                        { "@microsoft.graph.conflictBehavior", "replace" },
                    },
                },
            };
            if (contentType == "application/vnd.openxmlformats-officedocument.wordprocessingml.document")
            {
                fileSaveName += ".docx";
            }
            else if (contentType == "application/vnd.openxmlformats-officedocument.presentationml.presentation")
            {
                fileSaveName += ".pptx";
            }
            else if (contentType == "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
            {
                fileSaveName += ".xlsx";
            }

            //var uploadedFile = await graphClient.Drives[driveId].Root.ItemWithPath(pathToSave+"/"+fileSaveName).Content.PutAsync(content).ConfigureAwait(false);
            //return uploadedFile;
            string driveId = await GetDriveId(await GetSiteId().ConfigureAwait(false)).ConfigureAwait(false);
            await CreateFolder(driveId, pathToSave).ConfigureAwait(false);
            var uploadSession = await graphClient.Drives[driveId].Root.ItemWithPath(pathToSave + "/" + fileSaveName).CreateUploadSession.PostAsync(uploadSessionRequestBody).ConfigureAwait(false);

            // Max slice size must be a multiple of 320 KiB
            int maxSliceSize = 320 * 1024;
            var fileUploadTask = new LargeFileUploadTask<DriveItem>(
                uploadSession, content, maxSliceSize, graphClient.RequestAdapter);

            var totalLength = content.Length;
            // Create a callback that is invoked after each slice is uploaded
            IProgress<long> progress = new Progress<long>(async prog =>
            {
                try
                { //Console.WriteLine($"Uploaded {prog} bytes of {totalLength} bytes");
                    int percent = (int)(prog * 100 / totalLength);
                    await _hubContext.Clients.Client(connectionId).updateProgressbar(percent).ConfigureAwait(true);
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex.Message);
                }
            });

            try
            {
                // Upload the file
                var uploadResult = await fileUploadTask.UploadAsync(progress).ConfigureAwait(false);

                Console.WriteLine(uploadResult.UploadSucceeded ?
                    $"Upload complete, item ID: {uploadResult.ItemResponse.Id}" :
                    "Upload failed");
                return uploadResult.UploadSucceeded ? uploadResult.ItemResponse : null;
            }
            catch (ODataError ex)
            {
                Console.WriteLine($"Error uploading: {ex.Error?.Message}");
            }

            return null;
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            return null;
        }
    }
    public async Task<DriveItem> UploadFile(string pathToSave, string fileName, Stream content, string contentType, bool deleteDuplicate)
    {
        if (deleteDuplicate)
        {
            var (driveId, files) = await GetFileAllExist(pathToSave, fileName).ConfigureAwait(false);
            await DeleteFiles(driveId, files).ConfigureAwait(false);
        }
        return await UploadFile(pathToSave, fileName, content, contentType, "").ConfigureAwait(false);
    }

    public async Task<string> GetFileId(string fileName)
    {
        string siteId = await GetSiteId().ConfigureAwait(false);
        string driveId = await GetDriveId(siteId).ConfigureAwait(false);
        try
        {
            var files = await graphClient.Drives[driveId].Root.ItemWithPath(fileName).GetAsync().ConfigureAwait(false);
            return files.Id;
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            return null;
        }
    }
    public async Task<Stream> GetFileStreamAsync(string fileId)
    {
        string siteId = await GetSiteId().ConfigureAwait(false);
        string driveId = await GetDriveId(siteId).ConfigureAwait(false);
        try
        {
            var fStream = await graphClient.Drives[driveId].Items[fileId].Content.GetAsync().ConfigureAwait(false);
            return fStream;
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
        }
        return null;
    }
    public async Task<byte[]> GetFileBytesAsync(string fileId)
    {
        Stream stream = await GetFileStreamAsync(fileId).ConfigureAwait(false);
        using (var ms = new MemoryStream())
        {
            await stream.CopyToAsync(ms).ConfigureAwait(false);
            return ms.ToArray();
        }
    }
    public async Task<string> GetEmbedLink(string fileId)
    {
        string siteId = await GetSiteId().ConfigureAwait(false);
        string driveId = await GetDriveId(siteId).ConfigureAwait(false);
        try
        {
            PreviewPostRequestBody requestBody = new PreviewPostRequestBody()
            {
                Zoom = 1
            };
            var previewLink = await graphClient.Drives[driveId].Items[fileId].Preview.PostAsync(requestBody).ConfigureAwait(false);

            string result = previewLink.GetUrl;
            return result;
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            return null;
        }
    }
    private async Task<string> GetDriveId(string siteId)
    {
        var drive = await graphClient.Sites[siteId].Drive.GetAsync().ConfigureAwait(false);
        return drive.Id;
    }
    private async Task CreateFolder(string driveId, string pathToSave)
    {
        List<string> lstPath = pathToSave.Split('/').ToList();
        string folderName = lstPath[lstPath.Count - 1];

        lstPath.RemoveAt(lstPath.Count - 1);
        string path = "/" + string.Join("/", lstPath);
        var newFolder = new DriveItem
        {
            Name = folderName,
            Folder = new Folder(),
            AdditionalData = new Dictionary<string, object>
                        {
                            { "@microsoft.graph.conflictBehavior", "replace" }
                        }
        };
        await graphClient.Drives[driveId].Root.ItemWithPath(path).Children.PostAsync(newFolder).ConfigureAwait(false);
        return;

    }
}
