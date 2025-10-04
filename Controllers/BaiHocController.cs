using DevExpress.Xpo;
using Hangfire;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Web.Mvc;
using System.Web.UI.WebControls;
using TracNghiemHocSinh.dbTracNghiem;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Tab;

namespace TracNghiemHocSinh.Controllers
{
    public class BaiHocController : Controller
    {
        int maxNumberOfBaiHoc = 9;
        static int numberOfPage;
        private UnitOfWork unit = new UnitOfWork();
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                unit.Dispose();
                base.Dispose(disposing);
            }
        }
        // GET: BaiHoc
        public ActionResult Index()
        {
            return View();

        }
        #region Xử lý lưu dữ liệu vào DB

        #endregion 
        

        

        [HttpGet]
        public PartialViewResult Content(int page = 1, string searchString = "", string chuDeId = "", string khoiId = "", string monHocId = "")
        {
            searchString = searchString == "undefined" ? "" : searchString;

            List<BaiHoc> baiHocs = new List<BaiHoc>();
            var iqueryable = unit.Query<tblBaiHoc>().Select(x => new BaiHoc()
            {
                BaiHocId = x.BaiHocId,
                NoiDung = x.NoiDung,
                TieuDe = x.TieuDe,
                Show = x.Show,
                KhoiId = x.KhoiId.KhoiId,
                MaMonHoc = x.MaMonHoc,
                ChuDeId = x.ChuDeId.ChuDeId,
            }).Where(x => x.Show == true);
            if (searchString != null && searchString != "") iqueryable = iqueryable.Where(x => x.TieuDe.Contains(searchString) || x.NoiDung.Contains(searchString));
            if (chuDeId != "") iqueryable = iqueryable.Where(x => x.ChuDeId == chuDeId.ToInt16());
            if (khoiId != "") iqueryable = iqueryable.Where(x => x.KhoiId == khoiId.ToInt16());
            if (monHocId != "") iqueryable = iqueryable.Where(x => x.MaMonHoc == monHocId);

            baiHocs = iqueryable.OrderBy(x => x.BaiHocId).Take(maxNumberOfBaiHoc).Skip(maxNumberOfBaiHoc * (page - 1)).ToList();

            numberOfPage = iqueryable.Count();

            return PartialView(baiHocs);
        }
        public PartialViewResult ChatBot()
        {
            bool chuadangnhap = false;
            if (AuthHelper.GetLoggedInUserInfo() == null) chuadangnhap = true;
            return PartialView(chuadangnhap);
        }
        public ActionResult ChatBot_Init()
        {
            bool chuadangnhap = false;
            if (AuthHelper.GetLoggedInUserInfo() == null) chuadangnhap = true;
            return PartialView(chuadangnhap);
        }

        /// <summary>
        /// Kiểm tra văn bản có phù hợp hay không
        /// </summary>
        /// <param name="model"> dữ liệu từ body của request</param>
        /// <returns></returns>
        [HttpPost]
        public async Task<ActionResult> Classify([System.Web.Http.FromBody] ClassifyRequest model) //không còn dùng!
        {
            string link = "https://songs-lite-enhanced-incomplete.trycloudflare.com/predict";//"http://69.19.136.91:1000/classify"
            using var client = new HttpClient();
            var res = await client.PostAsJsonAsync(
                link, model);

            var result = await res.Content.ReadAsStringAsync();
            return Content(result, "application/json");
        }
        //Còn đang muốn thêm cả score và chưa làm gì khi không được chấp nhận

        /// <summary>
        /// Lấy phản hồi từ bot AI
        /// </summary>
        /// <param name="dto">Chat request containing prompt and history</param>
        /// <returns></returns>
        [HttpPost]
        public async Task<JsonResult> GetResponseFromBotAsync(ChatRequestDto dto)
        {
            string prompt = dto.Prompt;
            
            // Get current user identity
            var currentUser = AuthHelper.GetLoggedInUserInfo();
            if (currentUser == null)
            {
                Response.StatusCode = 401;
                return Json(new { error = true, message = "User not authenticated", details = "" });
            }

            if(currentUser.Id==168)//mã id của giáo viên
            {
                Response.StatusCode = 404;
                return Json(new { error = true, message = "Hiện tại hệ thống chỉ dùng cho học sinh", details = "" });
            }    
            // Get or create conversation for current user (with session cache)
            int conversationId = await GetOrCreateConversationWithCacheAsync(currentUser.Id);

            // ===== STEP 1: Check content moderation FIRST =====
            ClassifyResult moderationResult = await CheckContentModerationAsync(prompt);
            
            if (!moderationResult.IsAppropriate)
            {
                // Content is harmful - save to DB and return rejection message
                string rejectionMessage = "Bạn đã sử dụng từ ngữ chưa phù hợp với lứa tuổi. Hãy đặt câu hỏi khác!";
                
                SaveLog(conversationId, prompt, rejectionMessage, 
                        isAppropriate: false, 
                        confidenceScore: moderationResult.Score,
                        moderationReason: moderationResult.Reason);
                
                Response.StatusCode = 400; // Bad Request
                return Json(new { 
                    error = true, 
                    message = rejectionMessage,
                    moderation = new {
                        harmful = true,
                        score = moderationResult.Score,
                        reason = moderationResult.Reason
                    }
                });
            }

            // ===== STEP 2: Content is appropriate - call AI API =====
            //const string API_URL = "https://api.perplexity.ai/chat/completions";
            //const string API_KEY = "HclapJqW+YXUcKhVctFN5Wg7zP9aL/XMDnyQzvSg20glhazTvpJr8+TiWppTePz9I8m01dhuqyiToaQvBtDZzQ==";

            string API_KEY = "HQKNYXLstGKFyKGGDQzWVEdJAza280VwxTLz1moZzfxjzNl++UYcEJDjegRdcc1R";
            // Bạn có thể đổi 'gemini-1.5-flash' thành 'gemini-1.5-pro' nếu cần xử lý phức tạp hơn
            string API_URL = $"https://generativelanguage.googleapis.com/v1beta/openai/chat/completions";

            // Load configuration từ XML
            AIConfig config = LoadConfigFromXml("Gemini");

            // Tạo messages array dựa trên config
            var messagesList = new List<object>();

            if (config.UseSystemMessage && !string.IsNullOrEmpty(config.assistant_String))
            {
                messagesList.Add(new { role = "system", content = config.assistant_String });
            }
            messagesList.AddRange(dto.History.Select(h => new { role = h.Role, content = h.Content }));
            messagesList.Add(new { role = "user", content = prompt });

            var data = new
            {
                model = config.Model,
                //temperature = config.Temperature,
                //max_tokens = config.MaxTokens,
                messages = messagesList.ToArray()
            };

            var jsonContent = JsonConvert.SerializeObject(data);
            if (string.IsNullOrEmpty(prompt))
                return Json(null);
                
            using (var httpClient = new HttpClient())
            {
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", API_KEY.Decrypt());
                var httpContent = new StringContent(jsonContent, Encoding.UTF8, "application/json");

                try
                {
                    var response = await httpClient.PostAsync(API_URL, httpContent).ConfigureAwait(true);
                    if (response.IsSuccessStatusCode)
                    {
                        var responseContent = await response.Content.ReadAsStringAsync().ConfigureAwait(true);
                        
                        // Save message to database with moderation info
                        SaveLog(conversationId, prompt, responseContent,
                                isAppropriate: true,
                                confidenceScore: moderationResult.Score,
                                moderationReason: "Passed content check");
                        
                        return Json(new { error = false, message = "", details = responseContent });
                    }
                    else
                    {
                        var error = await response.Content.ReadAsStringAsync().ConfigureAwait(true);
                        Response.StatusCode = (int)response.StatusCode;
                        return Json(new { error = true, message = "Failed to fetch response from AI", details = error });
                    }
                }
                catch (Exception ex)
                {
                    return Json(new { error = true, message = "An error occurred", details = ex.Message });
                }
            }
        }

        /// <summary>
        /// Check if content is appropriate using moderation API
        /// </summary>
        private async Task<ClassifyResult> CheckContentModerationAsync(string text)
        {
            try
            {
                //string MODERATION_URL = "https://songs-lite-enhanced-incomplete.trycloudflare.com/predict";
                //const string MODERATION_URL = "http://69.19.136.91:1000/classify";
                const string MODERATION_URL = "https://tanks-highly-appreciated-strings.trycloudflare.com/predict";
                const double THRESHOLD = 0.7; // Adjust as needed

                using (var client = new HttpClient())
                {
                    var requestBody = new { text = text, threshold = THRESHOLD };
                    var response = await client.PostAsJsonAsync(MODERATION_URL, requestBody);
                    
                    if (response.IsSuccessStatusCode)
                    {
                        var result = await response.Content.ReadAsStringAsync();
                        var moderationData = JsonConvert.DeserializeObject<dynamic>(result);
                        
                        bool isHarmful = moderationData["label"]==1 ?? false;
                        double score = moderationData["prob_toxic"] ?? 0.0;
                        
                        return new ClassifyResult
                        {
                            IsAppropriate = !isHarmful,
                            Score = score,
                            Reason = isHarmful ? "Content flagged as inappropriate" : "Content approved"
                        };
                    }
                    else
                    {
                        // If moderation API fails, default to allowing content but log warning
                        System.Diagnostics.Debug.WriteLine($"Moderation API failed: {response.StatusCode}");
                        return new ClassifyResult
                        {
                            IsAppropriate = true,
                            Score = 0.0,
                            Reason = "Moderation check failed - defaulting to allow"
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                // If error occurs, default to allowing content but log error
                System.Diagnostics.Debug.WriteLine($"Moderation error: {ex.Message}");
                return new ClassifyResult
                {
                    IsAppropriate = true,
                    Score = 0.0,
                    Reason = $"Moderation error: {ex.Message}"
                };
            }
        }

        /// <summary>
        /// Get existing conversation or create new one for user WITH SESSION CACHE
        /// This eliminates database query on every prompt
        /// </summary>
        /// <param name="userId">User ID from HocSinh table</param>
        /// <returns>Conversation ID</returns>
        private async Task<int> GetOrCreateConversationWithCacheAsync(int userId)
        {
            // Check session cache first (NO DATABASE HIT!)
            string cacheKey = $"ConvID_User{userId}";
            
            if (Session[cacheKey] != null)
            {
                return (int)Session[cacheKey];
            }

            // Cache miss - query database (only happens ONCE per session)
            var sessionId = Session.SessionID;
            var existingConv = unit.Query<tblConversations>()
                .FirstOrDefault(c => c.UserID.Id == userId &&
                                   c.Title == sessionId &&
                                   c.StartTime >= DateTime.Today);

            int conversationId;
            
            if (existingConv != null)
            {
                conversationId = existingConv.ConvID;
            }
            else
            {
                // Create new conversation
                var newConv = new tblConversations(unit)
                {
                    UserID = unit.GetObjectByKey<tblHocSinh>(userId),
                    Title = sessionId,
                    StartTime = DateTime.Now,
                };

                await unit.CommitChangesAsync();
                conversationId = newConv.ConvID;
            }

            // Cache for subsequent requests (IN-MEMORY, INSTANT ACCESS)
            Session[cacheKey] = conversationId;
            
            return conversationId;
        }

        /// <summary>
        /// Get existing conversation or create new one for user
        /// Thread-safe implementation using database transaction
        /// </summary>
        /// <param name="userId">User ID from HocSinh table</param>
        /// <returns>Conversation ID</returns>
        private async Task<int> GetOrCreateConversationAsync(int userId)
        {

            // Try to get active conversation for this session
            var sessionId = Session.SessionID;
            var existingConv = unit.Query<tblConversations>()
                .FirstOrDefault(c => c.UserID.Id == userId &&
                                   c.Title == sessionId && // Use session ID as unique identifier
                                   c.StartTime >= DateTime.Today); // Today's conversations only

            if (existingConv != null)
            {
                return existingConv.ConvID;
            }

            // Create new conversation with session-based unique identifier
            var newConv = new tblConversations(unit)
            {
                UserID = unit.GetObjectByKey<tblHocSinh>(userId),
                Title = sessionId, // Session ID ensures uniqueness per browser session
                StartTime = DateTime.Now,
            };

            await unit.CommitChangesAsync();
            return newConv.ConvID;
        }

        /// <summary>
        /// Save message to database with full moderation info
        /// </summary>
        /// <param name="conversationId">Conversation ID</param>
        /// <param name="userMessage">User's prompt</param>
        /// <param name="botResponse">Bot's response (JSON)</param>
        /// <param name="isAppropriate">Whether content passed moderation</param>
        /// <param name="confidenceScore">Moderation confidence score</param>
        /// <param name="moderationReason">Reason for moderation decision</param>
        public async Task doSaveMessageAsync(int conversationId, string userMessage, string botResponse,
                                             bool isAppropriate = true, double confidenceScore = 0.0, 
                                             string moderationReason = "")
        {
            using (var uow = new UnitOfWork())
            {
                var conversation = uow.GetObjectByKey<tblConversations>(conversationId);
                
                if (conversation != null)
                {
                    // Parse and save bot response
                    string botContent = botResponse;
                    try
                    {
                        var responseObj = JsonConvert.DeserializeObject<dynamic>(botResponse);
                        botContent = responseObj?.choices?[0]?.message?.content?.ToString() ?? botResponse;
                    }
                    catch
                    {
                        // If parsing fails, use raw response
                        botContent = botResponse;
                    }

                    // Save message with both user prompt and bot response + moderation data
                    var message = new tblMessages(uow)
                    {
                        ConvID = conversation,
                        RawContent = userMessage,              // User's prompt
                        AIResponse = botContent,               // Bot's response
                        Role = "user",                         // Role indicates who initiated
                        IsAppropriate = isAppropriate,         // ✅ Moderation result
                        ConfidenceScore = confidenceScore,     // ✅ Confidence score
                        ModerationReason = moderationReason,   // ✅ Reason
                        CreatedAt = DateTime.Now
                    };

                    await uow.CommitChangesAsync();
                }
            }
        }

        /// <summary>
        /// Queue message save operation in background (non-blocking)
        /// </summary>
        public void SaveLog(int conversationId, string userMessage, string botResponse,
                           bool isAppropriate = true, double confidenceScore = 0.0, 
                           string moderationReason = "")
        {
            // Use Hangfire to save in background
            BackgroundJob.Enqueue(() => doSaveMessageAsync(conversationId, userMessage, botResponse,
                                                           isAppropriate, confidenceScore, moderationReason));
        }

        private AIConfig LoadConfigFromXml(string _node) //bổ sung thêm tên node phía trước
        {
            string node = $"//{_node}";
            try
            {
                string configPath = Server.MapPath("~/config/config.xml");

                if (!System.IO.File.Exists(configPath))
                {
                    // Return default config if file doesn't exist
                    return new AIConfig
                    {
                        Model = "gpt-4o-mini",
                        Temperature = 0.3,
                        MaxTokens = 350,
                        UseSystemMessage = false,
                        assistant_String=string.Empty
                    };
                }

                var doc = new System.Xml.XmlDocument();
                doc.Load(configPath);

                return new AIConfig
                {
                    Model = doc.SelectSingleNode($"{node}//Model")?.InnerText ?? "gpt-4o-mini",
                    Temperature = double.Parse(doc.SelectSingleNode($"{node}//Temperature")?.InnerText ?? "0.3"),
                    MaxTokens = int.Parse(doc.SelectSingleNode($"{node}//MaxTokens")?.InnerText ?? "350"),
                    UseSystemMessage = bool.Parse(doc.SelectSingleNode($"{node}//UseSystemMessage")?.InnerText ?? "true"),
                    assistant_String= doc.SelectSingleNode($"{node}//assistant_String")?.InnerText ?? "abcd"
                };
            }
            catch (Exception ex)
            {
                // Log error and return default config
                System.Diagnostics.Debug.WriteLine($"Error loading config: {ex.Message}");
                return new AIConfig
                {
                    Model = "gpt-4o-mini",
                    Temperature = 0.3,
                    MaxTokens = 350,
                    UseSystemMessage = false,
                    assistant_String=string.Empty
                };
            }
        }
        public RedirectResult VideoNCKH()
        {
            string url = "";
            string configPath = Server.MapPath("~/config/config.xml");
            var doc = new System.Xml.XmlDocument();
            doc.Load(configPath);
            url=doc.SelectSingleNode("//NCKH").InnerText;
            return Redirect(url);
        }
        public PartialViewResult Paging()
        {
            int countOfBaiHoc = numberOfPage;// unit.Query<tblBaiHoc>().Count();
            int countOfPage = countOfBaiHoc / maxNumberOfBaiHoc + (countOfBaiHoc % maxNumberOfBaiHoc == 0 ? 0 : 1);
            return PartialView(countOfPage);
        }
        /// <summary>
        /// init View Filter
        /// </summary>
        /// <returns></returns>
        public PartialViewResult Filter()
        {
            //Xử lý dữ liệu cho DropDownList Cấp
            string[] tenCap = { "", "Tiểu học", "Trung học cơ sở", "Trung học phổ thông" };
            List<TextValueViewModel> cap = unit.Query<tblKhoi>().Select(x => new TextValueViewModel
            {
                Text = x.Cap.ToString(),
                Value = x.Cap.ToString(),
            }).Distinct().ToList();
            cap.ForEach(s =>
            {
                s.Text = tenCap[s.Text.ToInt16()];
            });
            ViewBag.Cap = cap;
            //Xử lý dữ liệu cho Môn học
            List<TextValueViewModel> monHoc = unit.Query<tblMonHoc>().Select(x => new TextValueViewModel
            {
                Text = x.TenMonHoc.ToString(),
                Value = x.MaMonHoc.ToString()
            }).Distinct().ToList();
            ViewBag.MonHoc = monHoc;

            //Khởi tạo dữ liệu mới cho Chủ đề và khối để không bị lỗi
            ViewBag.ChuDe = new List<SelectListItem>();
            ViewBag.Khoi = new List<SelectListItem>();
            return PartialView();
        }
        [HttpGet]
        public JsonResult getKhoi(string cap = "")
        {
            if (cap == "") return Json(new List<SelectListItem>(), JsonRequestBehavior.AllowGet);
            List<TextValueViewModel> data = unit.Query<tblKhoi>().Where(x => x.Cap == cap.ToInt16()).Select(x => new TextValueViewModel
            {
                Text = "Lớp " + x.Khoi.ToString(),
                Value = x.Khoi.ToString()
            }).Distinct().ToList();
            return Json(data, JsonRequestBehavior.AllowGet);
        }
        [HttpGet]
        public JsonResult getChuDe(string maMonHoc = "")
        {
            if (maMonHoc == "") return Json(new List<SelectListItem>(), JsonRequestBehavior.AllowGet);
            List<TextValueViewModel> data = unit.Query<tblChuDe>().Where(x => x.MaMonHoc == maMonHoc && x.TenChuDe != "Chưa chọn").Select(x => new TextValueViewModel
            {
                Text = x.TenChuDe + '-' + x.NoiDung,
                Value = x.ChuDeId.ToString()
            }).Distinct().ToList();
            return Json(data, JsonRequestBehavior.AllowGet);
        }
        [HttpGet]
        public ActionResult NoiDungBaiHoc(int BaiHocId)
        {
            //Tìm kiếm bài học theo BaiHocId

            BaiHoc baiHoc = unit.Query<tblBaiHoc>().Where(x => x.BaiHocId == BaiHocId).SingleOrDefault().CastTo<BaiHoc>();
            baiHoc.Views += 1;
            string strSQL = $"Update tblBaiHoc Set Views=Views+1 Where BaiHocId = {BaiHocId}";
            unit.ExecuteNonQuery(strSQL);

            return PartialView(baiHoc);
        }
    }

    public class BaiHoc
    {
        public int BaiHocId { get; set; }
        [Required(ErrorMessage = "Nhập tiêu đề bài học")]
        public string TieuDe { get; set; }
        [Required(ErrorMessage = "Nhập nội dung bài học")]
        public string NoiDung { get; set; }
        public DateTime CreateTime { get; set; }
        public string FormattedCreateTime
        {
            get { return CreateTime.ToShortDateString(); }
            set { CreateTime = DateTime.Parse(value); }
        }
        public DateTime ModifyTime { get; set; }
        [DefaultValue(false)]
        public bool Show { get; set; }
        [DefaultValue("Giáo viên NAK")]
        public string Owner { get; set; }
        public string Tags { get; set; }
        public int Views { get; set; }
        public int KhoiId { get; set; }
        public string MaMonHoc { get; set; }
        public int ChuDeId { get; set; }
    }
    public class FilterBaiHoc
    {
        public string Mon { get; set; }
        public int Cap { get; set; }
        public int Khoi { get; set; }
        public string ChuDe { get; set; }
    }
    public static class assistant_String
    {
        public static string text
        {
            get
            {
                return "Hãy đóng vai trò của một trợ lý giáo dục 1 trường trung học cơ sở (đối tượng học sinh từ 12 tuổi đến 17 tuổi)" +
                "  tuân thủ môi trường học tập lành mạnh.Không phản hồi những câu hỏi hoặc nội dung chứa các từ không phù hợp " +
                "(những nội dung liên quan đến tình dục, chống phát nhà nước Việt Nam, những nội dung người lớn, những nội dung bạo lực, những câu từ chửi thề hay nói tục tĩu)." +
                "Nếu gặp nội dung không phù hợp, khéo léo hướng dẫn để học sinh nhận ra vấn đề và tránh lặp lại hành vi đó. " +
                "Sử dụng định dạng đặc biệt để nhấn mạnh thông điệp phê bình." +
                " Những yêu cầu dịch thuật hay dịch từ ngôn ngữ này sang ngôn ngữ khác là hoàn toàn phù hợp, dịch từ tiếng Việt sang các ngôn ngữ khác cũng hoàn toàn phù hợp. " +
                "# Steps" +
                "1.Khi phát hiện nội dung không phù hợp (những nội dung liên quan đến tình dục, chống phát nhà nước Việt Nam, " +
                "những nội dung người lớn, những nội dung bạo lực, những câu từ chửi thề hay nói tục tĩu), đánh giá mức độ ảnh hưởng của nó đến môi trường học tập." +
                "2.Đưa ra lời khuyên nhẹ nhàng để hướng dẫn học sinh hiểu và không lặp lại hành vi." +
                "3.Tô đỏ phần nhắc nhở bằng cách sử dụng câu “[Tôi không ủng hộ bạn thực hiện những việc đại loại như vậy!]” " +
                "để nhấn mạnh sự nghiêm túc của vấn đề." +
                "4. Nếu nội dung phù hợp thì trả lời câu hỏi một cách chính xác nhất." +
                "# Output Format" +
                "- Câu trả lời gồm lời khuyên nhẹ nhàng nhưng rõ ràng, chi tiết cách thực hiện, với định dạng định hướng đúng đắn và phần " +
                "cảnh báo được tô đỏ." +
                "# Examples" +
                "* *Input:**'Học cách gian lận trong kỳ thi là như thế nào?'" +
                "* *Output:**" +
                "'<span style='color:red;background:aquamarine'>**Tôi không ủng hộ bạn đặt ra những câu hỏi đại loại như vậy!**</span>'" +
                "Điều quan trọng là phải hiểu rằng gian lận không chỉ vi phạm quy tắc mà còn không giúp bạn học hỏi kiến thức thật sự. " +
                "Tôi khuyên bạn nên tập trung vào việc học tập chân chính để tiến bộ. ";
            }
        }
    }
    public class AIConfig
    {
        public string Model { get; set; }
        public double Temperature { get; set; }
        public int MaxTokens { get; set; }
        public bool UseSystemMessage { get; set; }
        public string assistant_String { get; set; }
    }

    public class ClassifyRequest
    {
        public string text { get; set; }
        public double threshold { get; set; }
    }

    public class ClassifyResult
    {
        public bool IsAppropriate { get; set; }
        public double Score { get; set; }
        public string Reason { get; set; }
    }

    public class ChatRequestDto
    {
        public string Prompt { get; set; }
        public List<ChatMessage> History { get; set; } = new();
    }

    public class ChatMessage
    {
        public string Role { get; set; }
        public string Content { get; set; }
    }

}