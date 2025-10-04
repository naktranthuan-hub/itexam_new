const closeBtn = document.querySelector(".close-btn");
const chatbox = document.querySelector(".chatbox");
const chatInput = document.querySelector(".chat-input textarea");
const sendChatBtn = document.querySelector(".chat-input span");

let userMessage = null;
const inputInitHeight = chatInput.scrollHeight;

const createChatLi = (message, className) => {
    // Create a chat <li> element with passed message and className
    const chatLi = document.createElement("li");
    chatLi.classList.add("chat", `${className}`);
    let chatContent = className === "outgoing" ? `<p></p>` : `<span class="fa-solid fa-robot"></span><p></p>`;
    chatLi.innerHTML = chatContent;
    chatLi.querySelector("p").textContent = message;
    return chatLi; // return chat <li> element
}
function renderContentWithCitations(content, citations) {
    // Ví dụ: content = "**2**[1]"  ; citations[0] = "https://en.wikipedia.org/wiki/1+1"
    let html = content;

    citations.forEach((url, index) => {
        const n = index + 1;
        const pattern = new RegExp(`\\[${n}\\]`, "g"); // tìm [1], [2], ...
        const linkHtml = `<a href="${url}" target="_blank" rel="noopener noreferrer">[${n}]</a>`;
        html = html.replace(pattern, linkHtml);
    });

    return html;
}

function renderContentWithoutCitations(content) {
    // Xoá toàn bộ [1], [2], [10]... trong text
    content = content.replace(/\[\d+\]/g, "");

    // Cắt khoảng trắng dư thừa
    content = content.trim();

    // Trả về HTML (ở đây cho nguyên văn, nếu cần có thể thêm xử lý Markdown)
    return content;
}

function renderSources(searchResults) {
    if (!searchResults || searchResults.length === 0) return "";

    const items = searchResults.map((sr, index) => {
        const n = index + 1;
        return `<li>[${n}] <a href="${sr.url}" target="_blank" rel="noopener noreferrer">${sr.title}</a></li>`;
    });

    return `</br><span>Nguồn tìm kiếm</span><ul class="ai-sources">${items.join("")}</ul>`;
}

const HISTORY_KEY = "chat_history_short";
const MAX_MESSAGES = 6; // 3 lượt hỏi–đáp gần nhất

function loadHistory() {
    const raw = sessionStorage.getItem(HISTORY_KEY);
    if (!raw) return [];
    try { return JSON.parse(raw); } catch { return []; }
}

function saveHistory(history) {
    sessionStorage.setItem(HISTORY_KEY, JSON.stringify(history));
}


function checkDate(userCode) {
    // Lấy thời gian hiện tại
    const currentTime = new Date();

    // Lấy thời gian đã lưu từ localStorage (giả sử lưu dưới dạng chuỗi)
    const storedTimeString = localStorage.getItem(userCode);
    const storedTime = new Date(storedTimeString);
    const currentDay = new Date(currentTime.getFullYear(), currentTime.getMonth(), currentTime.getDate());
    const storedDay = new Date(storedTime.getFullYear(), storedTime.getMonth(), storedTime.getDate());
    // So sánh
    if (currentDay > storedDay) {
        console.log('Thời gian hiện tại lớn hơn thời gian đã lưu');
        return true;
    } else {
        console.log('Thời gian hiện tại nhỏ hơn hoặc bằng thời gian đã lưu');
        return false;
    }
}
const BASE_URL = "http://69.19.136.91:1000";
const threshold = 0.5;
async function postJSON(path, body, timeoutMs = 15000) {
    const ctrl = new AbortController();
    const t = setTimeout(() => ctrl.abort(), timeoutMs);
    try {
        const res = await fetch(`${BASE_URL}${path}`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            // Nếu API có khóa: headers: { 'Content-Type':'application/json', 'X-API-Key': 'YOUR_KEY' }
            body: JSON.stringify(body),
            signal: ctrl.signal,
            mode: 'cors',
            credentials: 'omit'
        });
        const text = await res.text();
        console.log(text);
        if (!res.ok) throw new Error(`${res.status} ${res.statusText}: ${text}`);
        try { return JSON.parse(text); } catch { return text; }
    } finally {
        clearTimeout(t);
    }
}

async function postJSONv2(path, body, timeoutMs = 15000) {
    const ctrl = new AbortController();
    const t = setTimeout(() => ctrl.abort(), timeoutMs);
    try {
        const res = await fetch(`BaiHoc${path}`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            // Nếu API có khóa: headers: { 'Content-Type':'application/json', 'X-API-Key': 'YOUR_KEY' }
            body: JSON.stringify(body),
        });
        const text = await res.text();
        console.log(text);
        if (!res.ok) throw new Error(`${res.status} ${res.statusText}: ${text}`);
        try { return JSON.parse(text); } catch { return text; }
    } finally {
        clearTimeout(t);
    }
}

const generateResponse = async (chatElement) => {
    const messageElement = chatElement.querySelector("p");
    const API_URL = 'BaiHoc/GetResponseFromBotAsync';
    const currentCount = parseInt(localStorage.getItem('questionCount')) || 0;
    const checkdate = checkDate(localStorage.getItem('userCode'));
    const loadHistory = false;

    if (currentCount < 50 || checkdate) {
        // Chuẩn bị history ngắn hạn
        const history = loadHistory===true?loadHistory():[];
        const recent = history.slice(-MAX_MESSAGES);

        // Gửi yêu cầu POST tới API (moderation được xử lý ở server-side)
        $.ajax({
            url: API_URL,
            method: "POST",
            contentType: "application/json",
            globalError:false,
            data: JSON.stringify({
                prompt: userMessage,
                history: recent
            }),
            success: ((data) => {
                // ===== CHECK IF CONTENT WAS REJECTED =====
                if (data.error && data.moderation && data.moderation.harmful) {
                    messageElement.classList.add("error");
                    messageElement.textContent = data.message; // "Bạn đã sử dụng từ ngữ chưa phù hợp..."
                    
                    // Log moderation rejection
                    console.warn("Content rejected by moderation:", {
                        score: data.moderation.score,
                        reason: data.moderation.reason
                    });
                    
                    return; // Stop processing
                }

                // ===== CONTENT APPROVED - Process AI response =====
                const raw = JSON.parse(data.details);
                const content = raw.choices[0].message.content.trim();
                const citations = raw.citations || [];
                const searchResults = raw.search_results || [];

                const answerHtml = renderContentWithoutCitations(content);
                const sourcesHtml = renderSources(searchResults);

                messageElement.innerHTML = answerHtml + sourcesHtml;

                // Save to history for context
                history.push({ role: "user", content: userMessage });
                history.push({ role: "assistant", content: content });
                if (history.length > MAX_MESSAGES) {
                    history.splice(0, history.length - MAX_MESSAGES);
                }
                saveHistory(history);

                localStorage.setItem('questionCount', currentCount + 1);
            }),
            error: function (err) {
                messageElement.classList.add("error");
                
                // Check if it's a moderation rejection (status 400)
                if (err.status === 400 && err.responseJSON && err.responseJSON.moderation) {
                    messageElement.textContent = err.responseJSON.message;
                    console.warn("Content rejected:", err.responseJSON.moderation);
                } else {
                    // Other errors
                    messageElement.textContent = "Lỗi: " + (err.responseJSON?.message || err.statusText);
                }
            },
            complete: (() => {
                chatbox.scrollTop = chatbox.scrollHeight;
            }),
        });
    } else {
        messageElement.classList.add("error");
        messageElement.textContent = "Bạn đã đạt giới hạn hỏi cho ngày hôm nay! Hẹn ngày mai nhé!";
    }
}
const handleChat =async () => {
    userMessage = chatInput.value.trim(); // Get user entered message and remove extra whitespace
    if(!userMessage) return;

    // Clear the input textarea and set its height to default
    chatInput.value = "";
    chatInput.style.height = `${inputInitHeight}px`;

    // Append the user's message to the chatbox
    chatbox.appendChild(createChatLi(userMessage, "outgoing"));
    chatbox.scrollTo(0, chatbox.scrollHeight);
    
    setTimeout(async () => {
        // Display "Thinking..." message while waiting for the response
        const incomingChatLi = createChatLi("Đang chuẩn bị câu trả lời...", "incoming");
        chatbox.appendChild(incomingChatLi);
        chatbox.scrollTo(0, chatbox.scrollHeight);
        await generateResponse(incomingChatLi);
    }, 600);
}

chatInput.addEventListener("input", () => {
    // Adjust the height of the input textarea based on its content
    chatInput.style.height = `${inputInitHeight}px`;
    chatInput.style.height = `${chatInput.scrollHeight}px`;
});

chatInput.addEventListener("keydown", (e) => {
    // If Enter key is pressed without Shift key and the window 
    // width is greater than 800px, handle the chat
    if(e.key === "Enter" && !e.shiftKey && window.innerWidth > 800) {
        e.preventDefault();
        handleChat();
    }
});

sendChatBtn.addEventListener("click", handleChat);
closeBtn.addEventListener("click", () => document.body.classList.remove("show-chatbot"));
