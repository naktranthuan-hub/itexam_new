using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
public class OneDriveHelper
{

    public static async Task<string> UploadFileToOneDrive(string fileUploadPath, string namHoc, string kyKT, string tenLop, string fileSaveName)
    {
        //(string userId, string accessToken) =await GetUserId().ConfigureAwait(false);
        SharePointHelper sharePointHelper = new SharePointHelper();
        string accessToken = await sharePointHelper.GetAccessToken_bak().ConfigureAwait(false);
        string siteId = await GetSharePointSiteId("examdataonline", accessToken).ConfigureAwait(false);
        string chiTietBangDiem = fileSaveName.Split('-')[1];

        //Xử lý xóa file đã nộp mà bị sai mở rộng
        //Ví dụ bài làm là file word nhưng nộp file excel và sau đó nộp lại thì lúc đó sẽ có 2 file
        //Cần phải xóa hết file có tên trùng với phần chiTietBangDiemId vì nó là duy nhất


        if (string.IsNullOrEmpty(siteId))
        {
            //HttpContext.Current.AddError(new Exception("Không tìm thấy siteId"));
            return "Không tìm thấy siteId";
        }

        await IsFileExist(accessToken, siteId, $"{namHoc}/{kyKT}/{tenLop}", fileSaveName).ConfigureAwait(false);
        string fileName = Path.GetFileName(fileUploadPath);
        byte[] fileBytes = System.IO.File.ReadAllBytes(fileUploadPath);

        using (HttpClient client = new HttpClient())
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            var content = new ByteArrayContent(fileBytes);
            // Xác định loại nội dung dựa trên phần mở rộng của tệp
            string contentType = "application/octet-stream"; // Mặc định
            if (fileName.EndsWith(".docx", StringComparison.OrdinalIgnoreCase))
            {
                contentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
                fileSaveName += ".docx";
            }
            else if (fileName.EndsWith(".pptx", StringComparison.OrdinalIgnoreCase))
            {
                contentType = "application/vnd.openxmlformats-officedocument.presentationml.presentation";
                fileSaveName += ".pptx";
            }
            else if (fileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                fileSaveName += ".xlsx";
            }
            content.Headers.ContentType = new MediaTypeHeaderValue(contentType);


            //string uploadUrl = $"https://graph.microsoft.com/v1.0/users/{userId}/drive/root:/itexam.online_uploadedfiles/Lớp 7A4/{fileName}:/content";
            string uploadUrl = $"https://graph.microsoft.com/v1.0/sites/{siteId}/drive/root:/{namHoc}/{kyKT}/{tenLop}/{fileSaveName}:/content";



            var response = await client.PutAsync(uploadUrl, content).ConfigureAwait(true);
            if ((int)response.StatusCode == 423) return null;
            if (response.IsSuccessStatusCode)
            {
                string jsonResponse = await response.Content.ReadAsStringAsync().ConfigureAwait(true);
                return jsonResponse; // Trả về JSON chứa đường dẫn file
            }
            return null;
        }
    }
    public static async Task<string> GetOfficeOnlineLink(string fileId)
    {
        (string userId, string accessToken) = await GetUserId().ConfigureAwait(false);
        string siteId = await GetSharePointSiteId("examdataonline", accessToken).ConfigureAwait(false);
        using (HttpClient client = new HttpClient())
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            //string apiUrl = $"https://graph.microsoft.com/v1.0/users/{userId}/drive/items/{fileId}/preview";
            string apiUrl = $"https://graph.microsoft.com/v1.0/sites/{siteId}/drive/items/{fileId}";
            var body = new { type = "view", scope = "anonymous" };

            var response = await client.GetAsync(apiUrl).ConfigureAwait(true);
            if (response.IsSuccessStatusCode)
            {
                string jsonResponse = await response.Content.ReadAsStringAsync().ConfigureAwait(true);
                dynamic result = JsonConvert.DeserializeObject(jsonResponse);

                //return result.getUrl;
                return result.webUrl;
            }
            return null;
        }
    }
    public static async Task<Stream> GetFileStream(string fileId)
    {
        (string userId, string accessToken) = await GetUserId().ConfigureAwait(false);
        string siteId = await GetSharePointSiteId("examdataonline", accessToken).ConfigureAwait(false);
        using (HttpClient client = new HttpClient())
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            //string apiUrl = $"https://graph.microsoft.com/v1.0/users/{userId}/drive/items/{fileId}/preview";
            string apiUrl = $"https://graph.microsoft.com/v1.0/sites/{siteId}/drive/items/{fileId}/content";
            var body = new { type = "view", scope = "anonymous" };

            var response = await client.GetAsync(apiUrl).ConfigureAwait(true);
            if (response.IsSuccessStatusCode)
            {
                Stream jsonResponse = await response.Content.ReadAsStreamAsync().ConfigureAwait(true);
                return jsonResponse;
            }
            return null;
        }
    }
    public static async Task<byte[]> GetFileByteArray(string fileId)
    {
        (string userId, string accessToken) = await GetUserId().ConfigureAwait(false);
        string siteId = await GetSharePointSiteId("examdataonline", accessToken).ConfigureAwait(false);
        using (HttpClient client = new HttpClient())
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            //string apiUrl = $"https://graph.microsoft.com/v1.0/users/{userId}/drive/items/{fileId}/preview";
            string apiUrl = $"https://graph.microsoft.com/v1.0/sites/{siteId}/drive/items/{fileId}/content";
            var body = new { type = "view", scope = "anonymous" };

            var response = await client.GetAsync(apiUrl).ConfigureAwait(true);
            if (response.IsSuccessStatusCode)
            {
                byte[] jsonResponse = await response.Content.ReadAsByteArrayAsync().ConfigureAwait(true);
                return jsonResponse;
            }
            return null;
        }
    }

    private static async Task<string> GetSharePointSiteId(string siteName, string accessToken)
    {
        //string accessToken = await AuthHelper.GetAccessToken().ConfigureAwait(false);

        using (HttpClient client = new HttpClient())
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            string url = "https://graph.microsoft.com/v1.0/sites?search=" + siteName;
            HttpResponseMessage response = await client.GetAsync(url).ConfigureAwait(false);
            if (response.IsSuccessStatusCode)
            {
                string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

                dynamic result = JsonConvert.DeserializeObject(json);
                try
                {
                    int reCount = result.value.Count;

                    if (reCount > 0)
                    {
                        //return ((string)result.value[0].id).Split(',')[2]; // Lấy siteId
                        return result.value[0].id;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex.Message);
                    return null;
                }
            }
        }
        return null;
    }

    private static async Task<(string, string)> GetUserId()
    {
        SharePointHelper sharePointHelper = new SharePointHelper();
        string accessToken = await sharePointHelper.GetAccessToken().ConfigureAwait(false);
        using (HttpClient client = new HttpClient())
        {
            string userPrincipalName = "nak.tranthuan@tuyensinhthcs.edu.vn";
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            string url = $"https://graph.microsoft.com/v1.0/users?$filter=userPrincipalName eq '{userPrincipalName}'";

            HttpResponseMessage response = await client.GetAsync(url).ConfigureAwait(false);
            string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

            Console.WriteLine(json); // Debug lỗi nếu có

            if (response.IsSuccessStatusCode)
            {
                dynamic result = JsonConvert.DeserializeObject(json);
                return (result.value[0].id, accessToken);
            }
            else
            {
                Console.WriteLine($"Lỗi {response.StatusCode}: {json}");
                return (null, null);
            }
        }
    }

    private static async Task IsFileExist(string accessToken, string siteId, string pathToFind, string strToFind)
    {
        using (HttpClient client = new HttpClient())
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            string uploadUrl = $"https://graph.microsoft.com/v1.0/sites/{siteId}/drive/root:/{pathToFind}";
            var response = await client.GetAsync(uploadUrl).ConfigureAwait(false);
            if (response.IsSuccessStatusCode)
            {
                string jsonResponse = await response.Content.ReadAsStringAsync().ConfigureAwait(true);
                dynamic result = JsonConvert.DeserializeObject(jsonResponse);
                string idFolder = result.id; // Lấy id của thư mục theo đường dẫn pathToFind

                uploadUrl = $"https://graph.microsoft.com/v1.0/sites/{siteId}/drive/items/{idFolder}/children?$filter=startsWith(name,'{strToFind}')";
                response = await client.GetAsync(uploadUrl).ConfigureAwait(false);
                if (response.IsSuccessStatusCode)
                {
                    jsonResponse = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    Response files = JsonConvert.DeserializeObject<Response>(jsonResponse);

                    foreach (var file in files.Value)
                    {
                        if (file.Name.Contains(strToFind))
                        {
                            uploadUrl = $"https://graph.microsoft.com/v1.0/drives/{file.ParentReference.DriveId}/items/{file.Id}";
                            response = await client.DeleteAsync(uploadUrl).ConfigureAwait(false);
                        }
                    }
                }

            }
        }
    }
}
public class Response
{
    public List<FileItem> Value { get; set; }
}
public class FileItem
{
    public string Name { get; set; }
    public string Id { get; set; }
    public string WebUrl { get; set; }
    public ParentReference ParentReference { get; set; }
}
public class ParentReference
{
    public string DriveId { get; set; }
    public string Id { get; set; }
    public string Name { get; set; }
    public string Path { get; set; }
    public string SiteId { get; set; }
}
public class ResultFile
{
    public ResultFile()
    {
        this._fileId = "";
        this._fileName = "";
        this._fileSize = "";
        this._timeUpload = "";
        this._originalFileName = "";
        this._previewLink = "";
    }
    public ResultFile(string fileId, string fileName, string fileSize, string timeUpload, string originalFileName, string previewLink)
    {
        this._fileId = fileId;
        this._fileName = fileName;
        this._fileSize = fileSize;
        this._timeUpload = timeUpload;
        this._originalFileName = originalFileName;
        this._previewLink = previewLink;
    }
    private string _fileId;
    private string _fileName;
    private string _fileSize;
    private string _timeUpload;
    private string _originalFileName;
    private string _previewLink;
    public string fileId { get { return _fileId; } set { _fileId = value; } }
    public string fileName { get { return _fileName; } set { _fileName = value; } }
    public string fileSize { get { return _fileSize; } set { _fileSize = value; } }
    public string timeUpload { get { return _timeUpload; } set { _timeUpload = value; } }
    public string originalFileName { get { return _originalFileName; } set { _originalFileName = value; } }
    public string previewLink { get { return _previewLink; } set { _previewLink = value; } }
}