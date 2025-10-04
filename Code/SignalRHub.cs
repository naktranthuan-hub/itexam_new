using DevExpress.Xpo;
using Microsoft.AspNet.SignalR;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using TracNghiemHocSinh.dbTracNghiem;
namespace TracNghiemHocSinh.Code
{
    public class FileUploadHub : Hub
    {
        public async Task UpdateProgressbarUI(int progressPercentage)
        {
            await Clients.Caller.SendAsync("updateProgressbarUI", progressPercentage);
        }

        public string GetConnectionId()
        {
            return Context.ConnectionId;
        }
    }
    public class GameHub : Hub
    {
        private static Dictionary<string, Room> Rooms = new Dictionary<string, Room>();
        public void Connect(string playerName)
        {
            try
            {
                string connectionId = Context.ConnectionId;
                Room room = null;
                // Tìm phòng chờ hợp lệ
                room = Rooms.Values.FirstOrDefault(r =>
                    r.Player1 != null &&
                    r.Player2 == null &&
                    r.Player1.ConnectionId != connectionId);

                if (room == null)
                {
                    // Tạo phòng mới
                    string roomId = Guid.NewGuid().ToString();
                    room = new Room
                    {
                        RoomId = roomId,
                        Player1 = new Player { ConnectionId = connectionId, Name = playerName },
                        UsedWords = new List<string>()
                    };
                    Rooms[roomId] = room;

                    Clients.Caller.waiting("Đang chờ người chơi khác...");
                }
                else
                {
                    // Thêm người chơi vào phòng có sẵn
                    JoinExistingRoom(room, connectionId, playerName);
                }

            }
            catch (Exception ex)
            {
                Clients.Caller.showError("Không thể kết nối, vui lòng thử lại" + ex.Message);
            }
        }

        private void JoinExistingRoom(Room room, string connectionId, string playerName)
        {
            UnitOfWork unit = new UnitOfWork();

            var validator = new WordValidator();
            string startWord = validator.GetRandomWord();

            if (room.Player1 != null)
            {
                room.Player2 = new Player { ConnectionId = connectionId, Name = playerName };
                room.CurrentTurn = room.Player1;
                room.UsedWords.Add(startWord);

                // Thêm vào groups
                Groups.Add(room.Player1.ConnectionId, room.RoomId).Wait();
                Groups.Add(room.Player2.ConnectionId, room.RoomId).Wait();

                long player1GamePoint = unit.GetObjectByKey<tblHocSinh>(room.Player1.Name.Split('-')[0].ToInt16()).GamePoint;
                long player2GamePoint = unit.GetObjectByKey<tblHocSinh>(room.Player2.Name.Split('-')[0].ToInt16()).GamePoint;
                // Thông báo cho cả hai người chơi
                Clients.Client(room.Player1.ConnectionId).startGame($"Đối thủ: {playerName}", room.RoomId, startWord, player1GamePoint);
                Clients.Client(room.Player2.ConnectionId).startGame($"Đối thủ: {room.Player1.Name}", room.RoomId, startWord, player2GamePoint);
            }
        }
        public void WhoIsFirst(string roomId, string playerName)
        {
            if (!Rooms.ContainsKey(roomId)) return;

            var room = Rooms[roomId];
            bool isFirst = room.Player1?.Name == playerName;

            Clients.Caller.isFirstPlayer(isFirst);
        }
        public void StartNewGame(string roomId)
        {
            UnitOfWork unit = new UnitOfWork();

            if (!Rooms.ContainsKey(roomId))
                return;

            var room = Rooms[roomId];
            var validator = new WordValidator();
            string startWord = validator.GetRandomWord();

            room.UsedWords.Clear();
            room.CurrentWord = null;
            room.CurrentTurn = room.Player1;

            long player1GamePoint = unit.GetObjectByKey<tblHocSinh>(room.Player1.Name.Split('-')[0].ToInt16()).GamePoint;
            long player2GamePoint = unit.GetObjectByKey<tblHocSinh>(room.Player2.Name.Split('-')[0].ToInt16()).GamePoint;

            // Thông báo cho cả hai người chơi
            Clients.Client(room.Player1.ConnectionId).startGame($"Đối thủ: {room.Player2.Name}", room.RoomId, startWord, player1GamePoint);
            Clients.Client(room.Player2.ConnectionId).startGame($"Đối thủ: {room.Player1.Name}", room.RoomId, startWord, player2GamePoint);

        }
        public void SubmitWord(string roomId, string word)
        {
            if (!Rooms.ContainsKey(roomId))
                return;

            var room = Rooms[roomId];

            // Kiểm tra nếu không phải lượt của người chơi hiện tại
            if (room.CurrentTurn.ConnectionId != Context.ConnectionId)
            {
                Clients.Caller.showMessage("Không phải lượt của bạn!");
                return;
            }

            // Kiểm tra từ hợp lệ (có thể thêm logic kiểm tra từ ở đây)
            if (IsValidWord(word, room))
            {
                room.UsedWords.Add(word);
                room.CurrentWord = word;

                // Chuyển lượt chơi
                room.CurrentTurn = room.CurrentTurn.ConnectionId == room.Player1.ConnectionId
                    ? room.Player2
                    : room.Player1;

                // Gửi danh sách từ đã được chấp nhận và thông báo lượt chơi tiếp theo
                Clients.Group(roomId).wordAccepted(word, room.CurrentTurn.Name);
            }
            else
            {
                Clients.Caller.showMessage("Từ không hợp lệ!");
            }
        }
        public void EndGame(string roomId)
        {
            UnitOfWork unit = new UnitOfWork();

            if (!Rooms.ContainsKey(roomId))
                return;

            var room = Rooms[roomId];
            string strSQL = string.Format("UPDATE tblHocSinh SET GamePoint=GamePoint-1 WHERE ID={0}; ", room.CurrentTurn.Name.Split('-')[0]);
            strSQL += string.Format("UPDATE tblHocSinh SET GamePoint=GamePoint+1 WHERE ID={0};", room.CurrentTurn.ConnectionId == room.Player1.ConnectionId ? room.Player2.Name.Split('-')[0] : room.Player1.Name.Split('-')[0]);
            unit.ExecuteNonQuery(strSQL);
            unit.CommitChanges();
            StartNewGame(roomId);
        }
        private bool IsValidWord(string word, Room room)
        {
            // Kiểm tra từ hợp lệ (ví dụ: không trùng lặp, bắt đầu bằng chữ cái cuối của từ trước)
            if (room.UsedWords.Contains(word))
                return false;

            if (!string.IsNullOrEmpty(room.CurrentWord) && word.Split()[0].ToLower() != room.CurrentWord.Split()[1].ToLower())
                return false;

            return true;
            //var validator = new WordValidator();
            //return validator.IsValidWord(word);
        }
        private static readonly object _lock = new object();

        public override Task OnDisconnected(bool stopCalled)
        {
            try
            {
                string connectionId = Context.ConnectionId;
                Room disconnectedRoom = null;
                Player remainingPlayer = null;

                lock (_lock)
                {
                    // Tìm phòng của người chơi ngắt kết nối
                    disconnectedRoom = Rooms.Values.FirstOrDefault(r =>
                        r.Player1?.ConnectionId == connectionId ||
                        r.Player2?.ConnectionId == connectionId);

                    if (disconnectedRoom != null)
                    {
                        // Xác định người chơi còn lại
                        if (disconnectedRoom.Player1?.ConnectionId == connectionId)
                        {
                            TinhDiem(disconnectedRoom.Player1, disconnectedRoom.Player2);
                            remainingPlayer = disconnectedRoom.Player2;
                            disconnectedRoom.Player1 = null;
                        }
                        else
                        {
                            TinhDiem(disconnectedRoom.Player2, disconnectedRoom.Player1);

                            remainingPlayer = disconnectedRoom.Player1;
                            disconnectedRoom.Player2 = null;
                        }

                        // Xử lý người chơi còn lại
                        if (remainingPlayer != null)
                        {
                            HandleRemainingPlayer(remainingPlayer, disconnectedRoom.RoomId);
                        }
                        else
                        {
                            Rooms.Remove(disconnectedRoom.RoomId);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Log lỗi nếu cần
                return Task.FromException(ex);
            }

            return base.OnDisconnected(stopCalled);
        }

        private void TinhDiem(Player playerLeft, Player remainPlayer)
        {
            if (remainPlayer != null)
            {
                UnitOfWork unit = new UnitOfWork();
                //Trừ điểm cho người chơi thoát game
                string strSQL = string.Format("UPDATE tblHocSinh SET GamePoint=GamePoint-1 WHERE ID={0}; ", playerLeft.Name.Split('-')[0]);
                //Cộng điểm cho người chơi còn lại
                strSQL += string.Format("UPDATE tblHocSinh SET GamePoint=GamePoint+1 WHERE ID={0};", remainPlayer.Name.Split('-')[0]);
                unit.ExecuteNonQuery(strSQL);
            }
        }
        private void HandleRemainingPlayer(Player player, string oldRoomId)
        {
            try
            {
                // Tạo phòng mới cho người chơi còn lại
                string newRoomId = Guid.NewGuid().ToString();
                var newRoom = new Room
                {
                    RoomId = newRoomId,
                    Player1 = player,
                    UsedWords = new List<string>()
                };

                // Cập nhật trạng thái
                Rooms.Remove(oldRoomId);
                Rooms[newRoomId] = newRoom;

                // Cập nhật Groups
                Groups.Remove(player.ConnectionId, oldRoomId).Wait();
                Groups.Add(player.ConnectionId, newRoomId).Wait();

                // Thông báo cho người chơi
                Clients.Client(player.ConnectionId).playerLeft("Đối thủ đã thoát khỏi phòng");
                Clients.Client(player.ConnectionId).waiting("Đang chờ người chơi mới...");
            }
            catch (Exception ex)
            {
                // Xử lý lỗi
                Clients.Client(player.ConnectionId).showError("Có lỗi xảy ra, vui lòng thử lại" + ex.Message);
            }
        }
    }


    public class WordValidator
    {
        // Biến tĩnh chứa từ điển, sẽ được load chỉ 1 lần.
        private static HashSet<string> dictionary;

        // Khóa dùng để đảm bảo thread an toàn trong quá trình khởi tạo dictionary.
        private static readonly object lockObj = new object();

        /// <summary>
        /// Phương thức load từ điển từ file, chỉ thực hiện 1 lần cho toàn bộ ứng dụng.
        /// </summary>
        /// <param name="dictionaryPath">Đường dẫn đến file từ điển.</param>
        public static void LoadDictionary(string dictionaryPath)
        {
            dictionaryPath = HttpContext.Current.Server.MapPath("App_Data/" + dictionaryPath);
            // Nếu chưa có dictionary thì thực hiện load.
            if (dictionary == null)
            {
                lock (lockObj)
                {
                    if (dictionary == null)
                    {
                        dictionary = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                        if (File.Exists(dictionaryPath))
                        {
                            foreach (var line in File.ReadLines(dictionaryPath))
                            {
                                var word = line.Trim();
                                if (!string.IsNullOrEmpty(word))
                                {
                                    dictionary.Add(word);
                                }
                            }
                        }
                        else
                        {
                            throw new FileNotFoundException($"Không tìm thấy file từ điển tại: {dictionaryPath}");
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Kiểm tra xem từ có hợp lệ hay không dựa vào từ điển đã load.
        /// </summary>
        /// <param name="word">Từ cần kiểm tra.</param>
        /// <returns>True nếu từ hợp lệ, ngược lại False.</returns>
        public bool IsValidWord(string word)
        {
            if (string.IsNullOrWhiteSpace(word))
            {
                return false;
            }

            // dictionary được chia sẻ cho mọi instance của WordValidator.
            return dictionary.Contains(word);
        }
        public string GetRandomWord()
        {
            Random rnd = new Random();
            int index = rnd.Next(dictionary.Count);
            return dictionary.ElementAt(index);
        }
    }

    public class Room
    {
        public string RoomId { get; set; }
        public Player Player1 { get; set; }
        public Player Player2 { get; set; }
        public Player CurrentTurn { get; set; }
        public string CurrentWord { get; set; }
        public List<string> UsedWords { get; set; } = new List<string>();
    }

    public class Player
    {
        public string ConnectionId { get; set; }
        public string Name { get; set; }
    }
}