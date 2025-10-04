using Azure.Core;
using Azure.Identity;
using DevExpress.XtraPrinting.Native;
using Microsoft.AspNet.SignalR;
using Microsoft.Graph;
using Microsoft.Graph.Drives.Item.Items.Item.Preview;
using Microsoft.Graph.Models;
using Microsoft.Graph.Models.ODataErrors;
using Microsoft.Identity.Client;
using Microsoft.Kiota.Abstractions;
using Microsoft.Kiota.Abstractions.Serialization;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Policy;
using System.Text;
using System.Threading.Tasks;
using TracNghiemHocSinh;
using TracNghiemHocSinh.Code;
using TracNghiemHocSinh.Controllers;
using TracNghiemHocSinh.dbTracNghiem;
using DriveUpload = Microsoft.Graph.Drives.Item.Items.Item.CreateUploadSession;


public class SharePointTaiLieuHelper
{
    private static readonly Lazy<TokenCredential> _tokenCredential = new Lazy<TokenCredential>(() =>
    {
        var options = new TokenCredentialOptions { AuthorityHost = AzureAuthorityHosts.AzurePublicCloud };
        return new ClientSecretCredential(secretKey.tenantId, secretKey.clientId, secretKey.clientSecret, options);
    });
    
    private GraphServiceClient graphClient;
    static SecretKey secretKey = new SecretKey();
    
    // Lazy initialization cho SiteId và DriveId
    private readonly Lazy<Task<string>> _lazySiteId;
    private readonly Lazy<Task<string>> _lazyDriveId;
    
    public SharePointTaiLieuHelper()
    {
        secretKey = secretKey.GetSecretKey(TypeOfKey.TaiNguyen);
        if (graphClient == null)
        {
            graphClient = GetGraphServiceClientLazy();
        }
        
        // Khởi tạo lazy cho SiteId
        _lazySiteId = new Lazy<Task<string>>(async () =>
        {
            try
            {
                string siteName = "Tài nguyên Online";
                var sites = await graphClient.Sites.GetAsync().ConfigureAwait(false);
                var site = sites.Value.Find(x => x.DisplayName == siteName);
                return site?.Id;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting site ID: {ex.Message}");
                return null;
            }
        });
        
        // Khởi tạo lazy cho DriveId
        _lazyDriveId = new Lazy<Task<string>>(async () =>
        {
            try
            {
                var siteId = await GetSiteId().ConfigureAwait(false);
                if (string.IsNullOrEmpty(siteId))
                    return null;
                    
                var drive = await graphClient.Sites[siteId].Drive.GetAsync().ConfigureAwait(false);
                return drive?.Id;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting drive ID: {ex.Message}");
                return null;
            }
        });
    }

    public async Task<string> GetRootId(string file_folder_name)
    {
        string siteId = await GetSiteId().ConfigureAwait(false);
        string driveId = await GetDriveId(siteId).ConfigureAwait(false);
        try
        {
            var files = await graphClient.Drives[driveId].Root.ItemWithPath(file_folder_name).GetAsync().ConfigureAwait(false);
            return files.Id;
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            return null;
        }
    }
    public async Task<string> GetFileIdByLink(string link)
    {
        if (string.IsNullOrWhiteSpace(link))
            return null;

        string base64 = Convert.ToBase64String(
            Encoding.UTF8.GetBytes(link))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

        string encoded = $"u!{base64}";

        var driveItem = await graphClient
            .Shares[encoded]
            .DriveItem
            .GetAsync()
            .ConfigureAwait(false);

        return driveItem?.Id;
    }

    public async Task<List<GraphItem>> GetAllItemsAsync(string folderID)
    {
        var result = new List<GraphItem>();

        try
        {
            string driveId = await GetDriveId().ConfigureAwait(false);

            // Lấy page đầu tiên
            var itemsPage = await graphClient.Drives[driveId].Items[folderID].Children
                .GetAsync(config =>
                {
                    // Tăng số items per page (mặc định là 200, max là 999)
                    config.QueryParameters.Top = 999;

                    // Chọn các fields cần thiết để giảm bandwidth
                    config.QueryParameters.Select = new[] { "id", "name", "folder", "file", "size", "createdDateTime", "lastModifiedDateTime", "webUrl", "parentReference" };
                }).ConfigureAwait(false);

            // Lặp qua tất cả các pages
            while (itemsPage != null)
            {
                if (itemsPage.Value != null)
                {
                    foreach (var item in itemsPage.Value)
                    {
                        result.Add(new GraphItem
                        {
                            id = item.Id,
                            name = item.Name,
                            folder = item.Folder,
                            file = item.File,
                            size = item.Size,
                            createdDateTime = item.CreatedDateTime,
                            lastModifiedDateTime = item.LastModifiedDateTime,
                            webUrl = item.WebUrl,
                            path = item.ParentReference?.Path
                        });
                    }
                }

                // Kiểm tra nếu có thêm page
                if (!string.IsNullOrEmpty(itemsPage.OdataNextLink))
                {
                    // Sử dụng PageIterator để lấy page tiếp theo
                    // Tuy nhiên cách đơn giản hơn là break và return kết quả
                    // Vì thông thường số lượng items < 999

                    // Nếu cần lấy nhiều hơn 999 items, có thể dùng raw HTTP request
                    // hoặc PageIterator của SDK
                    break;
                }
                else
                {
                    // Không còn page nào nữa
                    break;
                }
            }
        }
        catch (ODataError odataEx)
        {
            Console.WriteLine($"OData Error getting items in folder '{folderID}': {odataEx.Error?.Code} - {odataEx.Error?.Message}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error getting items in folder '{folderID}': {ex.Message}");
        }

        return result;
    }

    /// <summary>
    /// Lấy tất cả items trong folder với pagination hoàn chỉnh (hỗ trợ > 999 items)
    /// </summary>
    public async Task<List<GraphItem>> GetAllItemsWithFullPaginationAsync(string folderID)
    {
        var result = new List<GraphItem>();

        try
        {
            string driveId = await GetDriveId().ConfigureAwait(false);

            // Sử dụng HttpClient để xử lý pagination thủ công
            var accessToken = await GetAccessToken().ConfigureAwait(false);
            using (var httpClient = new HttpClient())
            {
                httpClient.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

                string requestUrl = $"https://graph.microsoft.com/v1.0/drives/{driveId}/items/{folderID}/children?$select=id,name,folder,file,size,createdDateTime,lastModifiedDateTime&$top=999";

                while (!string.IsNullOrEmpty(requestUrl))
                {
                    var response = await httpClient.GetAsync(requestUrl).ConfigureAwait(false);
                    response.EnsureSuccessStatusCode();

                    var json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    var data = JsonConvert.DeserializeObject<GraphResponse>(json);

                    if (data?.value != null)
                    {
                        result.AddRange(data.value);
                    }

                    // Lấy URL của page tiếp theo
                    requestUrl = data?.nextLink;
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error getting all items with full pagination in folder '{folderID}': {ex.Message}");
        }

        return result;
    }

    /// <summary>
    /// Trích xuất skiptoken từ nextLink URL
    /// </summary>
    private string ExtractSkipToken(string nextLink)
    {
        if (string.IsNullOrEmpty(nextLink))
            return null;

        var uri = new Uri(nextLink);
        var query = System.Web.HttpUtility.ParseQueryString(uri.Query);
        return query["$skiptoken"];
    }

    /// <summary>
    /// Lấy chỉ các folders trong một folder
    /// </summary>
    public async Task<List<GraphItem>> GetFoldersAsync(string folderID)
    {
        var allItems = await GetAllItemsAsync(folderID).ConfigureAwait(false);
        return allItems.Where(item => item.IsFolder).ToList();
    }

    /// <summary>
    /// Lấy chỉ các files trong một folder
    /// </summary>
    public async Task<List<GraphItem>> GetFilesAsync(string folderID)
    {
        var allItems = await GetAllItemsAsync(folderID).ConfigureAwait(false);
        return allItems.Where(item => item.IsFile).ToList();
    }

    /// <summary>
    /// Tìm kiếm item theo tên trong một folder
    /// </summary>
    public async Task<GraphItem> FindItemByNameAsync(string folderID, string itemName)
    {
        try
        {
            string driveId = await GetDriveId().ConfigureAwait(false);

            var itemsPage = await graphClient.Drives[driveId].Items[folderID].Children
                .GetAsync(config =>
                {
                    config.QueryParameters.Filter = $"name eq '{itemName}'";
                    config.QueryParameters.Select = new[] { "id", "name", "folder", "file", "size", "createdDateTime", "lastModifiedDateTime", "webUrl", "parentReference" };
                }).ConfigureAwait(false);

            var item = itemsPage?.Value?.FirstOrDefault();

            if (item != null)
            {
                return new GraphItem
                {
                    id = item.Id,
                    name = item.Name,
                    folder = item.Folder,
                    file = item.File,
                    size = item.Size,
                    createdDateTime = item.CreatedDateTime,
                    lastModifiedDateTime = item.LastModifiedDateTime,
                    webUrl = item.WebUrl,
                    path = item.ParentReference?.Path
                };
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error finding item '{itemName}' in folder '{folderID}': {ex.Message}");
        }

        return null;
    }

    /// <summary>
    /// Đếm số lượng items (folders và files) trong một folder
    /// </summary>
    public async Task<(int folderCount, int fileCount)> CountItemsAsync(string folderID)
    {
        var items = await GetAllItemsAsync(folderID).ConfigureAwait(false);

        int folderCount = items.Count(item => item.IsFolder);
        int fileCount = items.Count(item => item.IsFile);

        return (folderCount, fileCount);
    }

    /// <summary>
    /// Lấy tất cả share links hiện có của một item
    /// </summary>
    public async Task<List<string>> GetExistingShareLinksAsync(string itemId)
    {
        var shareLinks = new List<string>();

        try
        {
            string driveId = await GetDriveId().ConfigureAwait(false);

            var permissions = await graphClient.Drives[driveId].Items[itemId].Permissions
                .GetAsync().ConfigureAwait(false);

            if (permissions?.Value != null)
            {
                foreach (var permission in permissions.Value)
                {
                    if (permission.Link != null && !string.IsNullOrEmpty(permission.Link.WebUrl))
                    {
                        shareLinks.Add(permission.Link.WebUrl);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error getting share links for item '{itemId}': {ex.Message}");
        }

        return shareLinks;
    }

    /// <summary>
    /// Lấy tất cả thông tin permissions của một item
    /// </summary>
    public async Task<List<ShareLinkInfo>> GetAllShareLinkInfoAsync(string itemId,string name)
    {
        var result = new List<ShareLinkInfo>();
        
        try
        {
            string driveId = await GetDriveId().ConfigureAwait(false);
            
            var permissions = await graphClient.Drives[driveId].Items[itemId].Permissions
                .GetAsync().ConfigureAwait(false);
            
            if (permissions?.Value != null)
            {
                foreach (var permission in permissions.Value)
                {
                    if (permission.Link != null)
                    {
                        result.Add(new ShareLinkInfo
                        {
                            permissionId = permission.Id,
                            itemId = itemId,
                            shareUrl = permission.Link.WebUrl,
                            type = permission.Link.Type,
                            scope = permission.Link.Scope,
                            expirationDateTime = permission.ExpirationDateTime,
                            hasPassword = permission.HasPassword ?? false,
                            createdBy = permission.GrantedToV2?.User?.DisplayName,
                            createdDateTime = permission.GrantedToV2?.User?.DisplayName != null ? DateTimeOffset.Now : null,
                            fileName = name
                        });
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error getting all share link info for item '{itemId}': {ex.Message}");
        }
        
        return result;
    }
    
    /// <summary>
    /// Lấy thông tin permissions của nhiều items cùng lúc (batch processing)
    /// </summary>
    /// <param name="itemIds">Danh sách item IDs</param>
    /// <param name="batchSize">Số lượng request xử lý song song (mặc định 10)</param>
    /// <returns>Dictionary với key là itemId và value là List ShareLinkInfo</returns>
    public async Task<Dictionary<string, List<ShareLinkInfo>>> GetAllShareLinkInfoBatchAsync(
        Dictionary<string,string> itemIds, 
        int batchSize = 10)
    {
        var results = new Dictionary<string, List<ShareLinkInfo>>();
        var semaphore = new System.Threading.SemaphoreSlim(batchSize);
        var tasks = new List<Task>();
        
        foreach (var itemId in itemIds)
        {
            await semaphore.WaitAsync().ConfigureAwait(false);
            
            var task = Task.Run(async () =>
            {
                try
                {
                    var info = await GetAllShareLinkInfoAsync(itemId.Key,itemId.Value).ConfigureAwait(false);
                    lock (results)
                    {
                        results[itemId.Key] = info;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error processing item {itemId}: {ex.Message}");
                    lock (results)
                    {
                        results[itemId.Key] = new List<ShareLinkInfo>();
                    }
                }
                finally
                {
                    semaphore.Release();
                }
            });
            
            tasks.Add(task);
        }
        
        await Task.WhenAll(tasks).ConfigureAwait(false);
        
        return results;
    }

    /// <summary>
    /// Lấy thông tin fileID và permissionID của 1 thư mục với link
    /// </summary>
    /// <param name="link">Link cần kiểm tra</param>
    /// <param name="parentfolderName">Tên thư mục cha đang chứa thư mục cần kiểm tra</param>
    /// <param name="dsLienKetDaCo">Danh sách liên kết có trong database để kiểm tra</param>
    /// <returns></returns>
    public async Task<string> GetIDWithLink(string link, string parentfolderName, List<string> dsLienKetDaCo)
    {
        string parentFolderId = await GetRootId(parentfolderName);
        //Lấy danh sách tất cả các thư mục có trong thư mục "Học liệu điện tử giáo viên❤️‍🔥"
        var lstShareLink = await GetFoldersAsync(parentFolderId);
        //Lọc lại những link chưa có trong database
        var dsLinkChuaCo_DB = lstShareLink.Where(x => !dsLienKetDaCo.Any(y => y == x.name.Right(-3))).ToList();

        //Lấy id của những ds chưa có và so sánh xem link chia sẽ có giống với link kiểm tra để trả về folderID
        List<ShareLinkInfo> getLink = new List<ShareLinkInfo>();
        foreach(var item in dsLinkChuaCo_DB)
        {
            getLink.AddRange(await GetAllShareLinkInfoAsync(item.id, item.name));
        }
        string result = null;
        getLink.ForEach(x => {
            if (link == x.shareUrl)
            {
                result = $"{x.itemId}|{x.permissionId}";
            }
        });
        
        return result;
    }

    /// <summary>
    /// Cập nhật expiration date cho share link
    /// </summary>
    /// <param name="itemId">ID của item được share</param>
    /// <param name="permissionId">ID của permission (lấy từ GetAllShareLinkInfoAsync)</param>
    /// <param name="expirationDateTime">Thời gian hết hạn mới</param>
    /// <returns>True nếu thành công</returns>
    public async Task<bool> UpdateShareLinkExpirationAsync(string itemId, string permissionId, DateTimeOffset expirationDateTime)
    {
        try
        {
            string driveId = await GetDriveId().ConfigureAwait(false);
            
            var permission = new Permission
            {
                ExpirationDateTime = expirationDateTime
            };
            
            await graphClient.Drives[driveId].Items[itemId].Permissions[permissionId]
                .PatchAsync(permission).ConfigureAwait(false);
            
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error updating share link expiration: {ex.Message}");
            return false;
        }
    }

    public async Task<DateTime?> GetPermissionExpiration(string itemId, string permissionId)
    {
        try
        {
            string driveId = await GetDriveId().ConfigureAwait(false);
            // Truy vấn trực tiếp permission cụ thể
            var permission = await graphClient.Drives[driveId].Items[itemId]
                .Permissions[permissionId]
                .GetAsync();

            // Trả về ngày hết hạn (có thể null nếu link không đặt thời hạn)
            return permission.ExpirationDateTime?.DateTime;
        }
        catch (Exception ex)
        {
            return null;
        }
    }

    /// <summary>
    /// Cập nhật expiration date cho nhiều permissions cùng lúc (batch processing)
    /// </summary>
    /// <param name="updates">Dictionary với key là "itemId|permissionId" và value là expirationDateTime mới</param>
    /// <param name="batchSize">Số lượng request xử lý song song (mặc định 10)</param>
    /// <returns>Dictionary với key là "itemId|permissionId" và value là true/false</returns>
    public async Task<Dictionary<string, bool>> UpdateShareLinkExpirationBatchAsync(
        Dictionary<string, DateTimeOffset> updates, 
        int batchSize = 10)
    {
        var results = new Dictionary<string, bool>();
        var semaphore = new System.Threading.SemaphoreSlim(batchSize);
        var tasks = new List<Task>();
        
        foreach (var kvp in updates)
        {
            await semaphore.WaitAsync().ConfigureAwait(false);
            
            var key = kvp.Key; // Format: "itemId|permissionId"
            var expirationDateTime = kvp.Value;
            
            var task = Task.Run(async () =>
            {
                try
                {
                    var parts = key.Split('|');
                    if (parts.Length != 2)
                    {
                        throw new ArgumentException($"Invalid key format: {key}. Expected format: itemId|permissionId");
                    }
                    
                    string itemId = parts[0];
                    string permissionId = parts[1];
                    
                    var success = await UpdateShareLinkExpirationAsync(itemId, permissionId, expirationDateTime).ConfigureAwait(false);
                    lock (results)
                    {
                        results[key] = success;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error updating {key}: {ex.Message}");
                    lock (results)
                    {
                        results[key] = false;
                    }
                }
                finally
                {
                    semaphore.Release();
                }
            });
            
            tasks.Add(task);
        }
        
        await Task.WhenAll(tasks).ConfigureAwait(false);
        
        return results;
    }

    private async Task<string> GetDriveId(string siteId)
    {
        var drive = await graphClient.Sites[siteId].Drive.GetAsync().ConfigureAwait(false);
        return drive.Id;
    }
    
    public async Task<string> GetDriveId()
    {
        return await _lazyDriveId.Value.ConfigureAwait(false);
    }

    public async Task<string> GetAccessToken()
    {
        var app = ConfidentialClientApplicationBuilder.Create(secretKey.clientId)
            .WithClientSecret(secretKey.clientSecret)
            .WithAuthority(new Uri($"https://login.microsoftonline.com/{secretKey.tenantId}/v2.0"))
            .Build();

        string[] scopes = { "https://graph.microsoft.com/.default" };
        var result = await app.AcquireTokenForClient(scopes).ExecuteAsync().ConfigureAwait(false);

        return result.AccessToken;
    }
    
    public async Task<string> GetSiteId()
    {
        return await _lazySiteId.Value.ConfigureAwait(false);
    }
    
    public async Task<string> GetSiteId(string siteName)
    {
        try
        {
            var sites = await graphClient.Sites.GetAsync().ConfigureAwait(false);
            var site = sites.Value.Find(x => x.DisplayName == siteName);
            return site?.Id;
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            return null;
        }
    }

    #region Private Members
    private GraphServiceClient GetGraphServiceClientLazy()
    {
        var scopes = new[] { "https://graph.microsoft.com/.default" };
        var graphServiceClient = new GraphServiceClient(_tokenCredential.Value, scopes);
        return graphServiceClient;
    }
    #endregion
}

public enum TypeOfKey
{
    TaiNguyen = 1,
    NopBai = 2
}
public class SecretKey
{

    public SecretKey() { }
    public SecretKey GetSecretKey(TypeOfKey typeOfKey)
    {
        SecretKey secretKey;
        switch (typeOfKey)
        {
            case TypeOfKey.TaiNguyen:
                secretKey = new SecretKey
                {
                    tenantId = "040a68a4-986c-4029-91d3-804e26032a77",
                    clientId = "2cee2afd-952d-4707-85fb-8024869f3fa7",
                    clientSecret = LoadXML.GetConfigValue("clientSecret_SharePoint_TaiNguyenOnline", true)
                };
                break;
            case TypeOfKey.NopBai:
                secretKey = new SecretKey
                {
                    tenantId = "fd3a56c8-5a00-4817-ac69-f1cf4c8974ea",
                    clientId = "93b0d5cc-6483-4715-8e9d-d1a091937c94",
                    clientSecret = LoadXML.GetConfigValue("clientSecret_OfficeAPI", true)
                };
                break;
            default:
                secretKey = new SecretKey();
                break;
        }
        return secretKey;
    }
    public string tenantId { get; private set; }
    public string clientId { get; private set; }
    public string clientSecret { get; private set; }
}

public class GraphItem
{
    public string id { get; set; }
    public string name { get; set; }
    public object folder { get; set; }
    public object file { get; set; }

    /// <summary>
    /// Kiểm tra xem item này có phải là folder không
    /// </summary>
    public bool IsFolder => folder != null;

    /// <summary>
    /// Kiểm tra xem item này có phải là file không
    /// </summary>
    public bool IsFile => file != null;

    /// <summary>
    /// Kích thước file (nếu là file)
    /// </summary>
    public long? size { get; set; }

    /// <summary>
    /// Thời gian tạo
    /// </summary>
    public DateTimeOffset? createdDateTime { get; set; }

    /// <summary>
    /// Thời gian chỉnh sửa cuối cùng
    /// </summary>
    public DateTimeOffset? lastModifiedDateTime { get; set; }

    /// <summary>
    /// URL để xem/mở item trên SharePoint
    /// </summary>
    public string webUrl { get; set; }

    /// <summary>
    /// URL để share item (nếu có)
    /// </summary>
    public string shareUrl { get; set; }

    /// <summary>
    /// Đường dẫn đầy đủ của item
    /// </summary>
    public string path { get; set; }
}

/// <summary>
/// Thông tin chi tiết về share link
/// </summary>
public class ShareLinkInfo
{
    /// <summary>
    /// ID của permission/share link
    /// </summary>
    public string permissionId { get; set; }
    
    /// <summary>
    /// ID của item được share
    /// </summary>
    public string itemId { get; set; }
    
    /// <summary>
    /// URL của share link
    /// </summary>
    public string shareUrl { get; set; }
    
    /// <summary>
    /// Loại link: view, edit, embed
    /// </summary>
    public string type { get; set; }
    
    /// <summary>
    /// Phạm vi: anonymous, organization
    /// </summary>
    public string scope { get; set; }
    
    /// <summary>
    /// Mật khẩu bảo vệ (nếu có)
    /// </summary>
    public string password { get; set; }
    
    /// <summary>
    /// Có yêu cầu mật khẩu không
    /// </summary>
    public bool hasPassword { get; set; }
    
    /// <summary>
    /// Ngày hết hạn
    /// </summary>
    public DateTimeOffset? expirationDateTime { get; set; }
    
    /// <summary>
    /// Người tạo share link
    /// </summary>
    public string createdBy { get; set; }
    
    /// <summary>
    /// Thời gian tạo
    /// </summary>
    public DateTimeOffset? createdDateTime { get; set; }
    
    /// <summary>
    /// Link có cho phép download không
    /// </summary>
    public bool? preventDownload { get; set; }
    public string fileName { get; set; }
}

public class GraphResponse
{
    public List<GraphItem> value { get; set; }
    public string nextLink { get; set; }
}
