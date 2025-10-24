using CaroGameLibrary;
using CaroGameLibrary.Database;
using CaroGameLibrary.Models;
using System;
using System.Collections.Concurrent; // Thêm namespace này cho ConcurrentDictionary
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace CaroGameServer
{
    /// <summary>
    /// Lớp Server chính, quản lý toàn bộ logic phía máy chủ cho game Caro.
    /// </summary>
    public class Server
    {
        // Thành phần mạng chính để lắng nghe kết nối.
        private TcpListener listener;
        // Cờ trạng thái cho biết server có đang chạy hay không.
        private bool isRunning;

        // Trình quản lý cơ sở dữ liệu để xử lý xác thực người dùng và dữ liệu game.
        internal readonly DatabaseManager db = new DatabaseManager();

        // Danh sách các client hiện đang kết nối với server.
        private readonly List<ClientHandler> clients = new List<ClientHandler>();
        // Danh sách các phòng game hiện đang hoạt động trên server.
        private readonly List<GameRoom> gameRooms = new List<GameRoom>();

        // DANH SÁCH MỚI: Theo dõi các người dùng đã đăng nhập thành công.
        // Sử dụng ConcurrentDictionary để an toàn cho đa luồng.
        private readonly ConcurrentDictionary<string, ClientHandler> loggedInUsers = new ConcurrentDictionary<string, ClientHandler>();

        // Các đối tượng khóa để đảm bảo an toàn luồng khi truy cập các danh sách chia sẻ.
        private readonly object clientsLock = new object();
        private readonly object gameRoomsLock = new object();

        // Biến này giữ một người chơi đang chờ đợi trong hàng đợi tìm trận (matchmaking).
        private ClientHandler waitingPlayer = null;

        // Tham chiếu đến form giao diện người dùng quản lý server.
        private ServerForm managementForm;

        /// <summary>
        /// Khởi tạo và bắt đầu server, lắng nghe các kết nối đến từ các client.
        /// </summary>
        /// <param name="port">Cổng mạng mà server sẽ chạy và lắng nghe.</param>
        public void StartServer(int port)
        {
            try
            {
                // Khởi tạo TcpListener để lắng nghe trên bất kỳ địa chỉ IP nào với cổng đã cho.
                listener = new TcpListener(IPAddress.Any, port);
                listener.Start(); // Bắt đầu lắng nghe.
                isRunning = true; // Đặt trạng thái server là đang chạy.
                Console.WriteLine($"Server is running on port {port}...");
                LogToManagementForm($"Server started on port {port}...", Color.Green); // Ghi log khi server khởi động vào form quản lý.

                // Vòng lặp chính để liên tục chấp nhận các kết nối mới từ client.
                while (isRunning)
                {
                    // Chấp nhận một yêu cầu kết nối đang chờ xử lý và tạo một TcpClient.
                    TcpClient tcpClient = listener.AcceptTcpClient();

                    // Tạo một trình xử lý mới cho client đã kết nối này.
                    ClientHandler clientHandler = new ClientHandler(tcpClient, this);

                    // Thêm client mới vào danh sách clients một cách an toàn cho luồng.
                    lock (clientsLock)
                    {
                        clients.Add(clientHandler);
                    }

                    // Bắt đầu một luồng mới để xử lý giao tiếp riêng biệt với client này.
                    Thread clientThread = new Thread(clientHandler.Run);
                    clientThread.Start();

                    // Ghi log thông báo về client mới kết nối vào form quản lý.
                    LogToManagementForm($"New client connected: {clientHandler.ClientAddress}", Color.Gray);
                }
            }
            catch (SocketException sex) // Xử lý cụ thể cho các lỗi liên quan đến socket (ví dụ: cổng đã được sử dụng).
            {
                Console.WriteLine($"Network error during server startup: {sex.Message}");
                LogToManagementForm($"Network error: {sex.Message}", Color.Red);
            }
            catch (Exception ex) // Xử lý các loại ngoại lệ chung khác.
            {
                Console.WriteLine($"Server error: {ex.Message}");
                LogToManagementForm($"Server error: {ex.Message}", Color.Red);
            }
        }

        /// <summary>
        /// Thiết lập tham chiếu đến form quản lý server.
        /// Điều này cho phép logic server cập nhật giao diện người dùng (UI) của form.
        /// </summary>
        /// <param name="form">Instance của ServerForm.</param>
        public void SetManagementForm(ServerForm form)
        {
            this.managementForm = form;
        }

        /// <summary>
        /// Ghi một tin nhắn vào log chat trên form quản lý server.
        /// Phương thức này an toàn cho luồng vì nó ủy quyền việc cập nhật UI cho chính form.
        /// </summary>
        /// <param name="message">Nội dung tin nhắn.</param>
        /// <param name="color">Màu để hiển thị tin nhắn.</param>
        internal void LogToManagementForm(string message, Color color)
        {
            // Kiểm tra xem tham chiếu đến form quản lý đã được thiết lập chưa.
            if (managementForm != null)
            {
                // Ủy quyền việc ghi log cho phương thức cập nhật của form,
                // phương thức này sẽ tự động xử lý Invoke nếu cần thiết để đảm bảo an toàn cho luồng UI.
                managementForm.UpdateServerChatLog(message, color);
            }
            else
            {
                // Ghi lỗi vào console nếu tham chiếu form là null (có thể xảy ra nếu form chưa được khởi tạo).
                Console.WriteLine($"[SERVER LOG ERROR]: Management form is null. Message: {message}");
            }
        }

        /// <summary>
        /// Xử lý các yêu cầu khác nhau được gửi từ các client đã kết nối.
        /// Đây là trung tâm chính để xử lý các lệnh từ client.
        /// </summary>
        /// <param name="request">Gói dữ liệu yêu cầu nhận được từ client.</param>
        /// <param name="sender">Instance ClientHandler đã gửi yêu cầu.</param>
        public void ProcessClientRequest(SocketData request, ClientHandler sender)
        {
            // Cố gắng tìm phòng game mà người gửi hiện đang ở.
            // Điều này được thực hiện một lần ở đầu phương thức nếu nhiều trường hợp cần thông tin này.
            GameRoom currentRoom = null;
            lock (gameRoomsLock)
            {
                currentRoom = gameRooms.FirstOrDefault(r => r.HasPlayer(sender));
            }

            // Tùy chọn: Ghi log mọi yêu cầu đến để gỡ lỗi (có thể bỏ comment để bật).
            // LogToManagementForm($"[REQUEST]: {request.Command} from {sender.Username ?? sender.ClientAddress}, Msg: '{request.Message}'", Color.DarkGray);

            switch (request.Command)
            {
                // Xử lý yêu cầu đăng nhập từ client.
                case SocketCommand.LOGIN_REQUEST:
                    {
                        try
                        {
                            string[] loginParts = request.Message.Split('|');
                            // Xác thực định dạng đầu vào cho yêu cầu đăng nhập.
                            if (loginParts.Length < 2)
                            {
                                sender.Send(new SocketData(SocketCommand.LOGIN_FAIL, "Invalid login data.", Point.Empty));
                                LogToManagementForm($"[LOGIN FAILED]: Invalid data from {sender.ClientAddress}", Color.Orange);
                                break;
                            }

                            string username = loginParts[0];
                            string passwordHash = loginParts[1];

                            // BƯỚC MỚI: KIỂM TRA NẾU TÀI KHOẢN ĐÃ ĐĂNG NHẬP
                            if (loggedInUsers.ContainsKey(username))
                            {
                                sender.Send(new SocketData(SocketCommand.LOGIN_FAIL, "This account is already logged in elsewhere.", Point.Empty));
                                LogToManagementForm($"[LOGIN FAILED]: Account '{username}' already logged in from {loggedInUsers[username].ClientAddress}", Color.Orange);
                                break; // Ngăn không cho đăng nhập tiếp
                            }

                            // Cố gắng đăng nhập người dùng thông qua trình quản lý cơ sở dữ liệu.
                            bool isLoggedIn = db.Login(username, passwordHash);

                            if (isLoggedIn)
                            {
                                sender.Username = username; // Đặt tên người dùng cho trình xử lý client.
                                // BƯỚC MỚI: THÊM NGƯỜI DÙNG VÀO DANH SÁCH ĐÃ ĐĂNG NHẬP
                                if (loggedInUsers.TryAdd(username, sender))
                                {
                                    sender.Send(new SocketData(SocketCommand.LOGIN_SUCCESS, "Login successful!", Point.Empty));
                                    // Phát sóng cập nhật danh sách người chơi cho tất cả các client
                                    BroadcastPlayerListUpdateToAllExcept(null); // Không loại trừ ai để tất cả đều cập nhật
                                    LogToManagementForm($"[LOGIN SUCCESS]: {sender.Username} from {sender.ClientAddress}", Color.Green);
                                }
                                else
                                {
                                    // Trường hợp hiếm: không thể thêm vào dictionary (có thể do race condition)
                                    sender.Send(new SocketData(SocketCommand.LOGIN_FAIL, "Login failed due to internal server error.", Point.Empty));
                                    LogToManagementForm($"[LOGIN ERROR]: Failed to add '{username}' to loggedInUsers dictionary.", Color.Red);
                                }
                            }
                            else
                            {
                                sender.Send(new SocketData(SocketCommand.LOGIN_FAIL, "Invalid username or password.", Point.Empty));
                                LogToManagementForm($"[LOGIN FAILED]: {username} from {sender.ClientAddress} (Invalid credentials)", Color.Orange);
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"Error processing LOGIN_REQUEST from {sender.ClientAddress}: {ex.Message}");
                            sender.Send(new SocketData(SocketCommand.LOGIN_FAIL, "System error, please try again.", Point.Empty));
                            LogToManagementForm($"[LOGIN ERROR]: {sender.ClientAddress} - {ex.Message}", Color.Red);
                        }
                        break;
                    }

                // Xử lý yêu cầu đăng ký từ client.
                case SocketCommand.REGISTER_REQUEST:
                    {
                        try
                        {
                            string[] registerParts = request.Message.Split('|');
                            // Xác thực định dạng đầu vào cho yêu cầu đăng ký.
                            if (registerParts.Length < 4)
                            {
                                sender.Send(new SocketData(SocketCommand.REGISTER_FAIL, "Incomplete registration information.", Point.Empty));
                                LogToManagementForm($"[REGISTER FAILED]: Incomplete data from {sender.ClientAddress}", Color.Orange);
                                break;
                            }

                            string username = registerParts[0];
                            string name = registerParts[1];
                            string email = registerParts[2];
                            string passwordHash = registerParts[3];

                            // Cố gắng đăng ký người dùng thông qua trình quản lý cơ sở dữ liệu.
                            bool isRegistered = db.RegisterUser(username, name, email, passwordHash);

                            if (isRegistered)
                            {
                                sender.Send(new SocketData(SocketCommand.REGISTER_SUCCESS, "Registration successful!", Point.Empty));
                                LogToManagementForm($"[REGISTER SUCCESS]: New user {username} from {sender.ClientAddress}", Color.Green);
                            }
                            else
                            {
                                sender.Send(new SocketData(SocketCommand.REGISTER_FAIL, "Registration failed. Username may already be in use.", Point.Empty));
                                LogToManagementForm($"[REGISTER FAILED]: {username} from {sender.ClientAddress} (Username already in use)", Color.Orange);
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"Error processing REGISTER_REQUEST from {sender.ClientAddress}: {ex.Message}");
                            sender.Send(new SocketData(SocketCommand.REGISTER_FAIL, "System error, please try again.", Point.Empty));
                            LogToManagementForm($"[REGISTER ERROR]: {sender.ClientAddress} - {ex.Message}", Color.Red);
                        }
                        break;
                    }

                // Xử lý yêu cầu lấy danh sách người chơi từ client.
                case SocketCommand.GET_PLAYER_LIST:
                    {
                        string playerListMessage = GetPlayerListMessage(); // Lấy danh sách người chơi hiện có.
                        sender.Send(new SocketData(SocketCommand.PLAYER_LIST_UPDATE, playerListMessage, Point.Empty)); // Gửi danh sách cập nhật.
                        // Tùy chọn: Ghi log yêu cầu danh sách người chơi.
                        // LogToManagementForm($"[PLAYER LIST REQUEST]: {sender.Username ?? sender.ClientAddress} received player list.", Color.LightGray);
                        break;
                    }

                // Xử lý khi một client thách đấu một người chơi khác.
                case SocketCommand.CHALLENGE_PLAYER:
                    {
                        string targetUsername = request.Message;
                        ClientHandler targetPlayer = null;
                        // Tìm người chơi mục tiêu trong danh sách đã đăng nhập
                        if (loggedInUsers.TryGetValue(targetUsername, out targetPlayer))
                        {
                            // targetPlayer đã được tìm thấy
                        }
                        else
                        {
                            // Không tìm thấy người chơi mục tiêu trong danh sách đã đăng nhập
                            sender.Send(new SocketData(SocketCommand.NOTIFY, "Player does not exist or is offline.", Point.Empty));
                            LogToManagementForm($"[CHALLENGE FAILED]: {sender.Username} challenged offline/non-existent {targetUsername}", Color.Orange);
                            break;
                        }

                        // Kiểm tra xem người chơi mục tiêu đã ở trong một trận đấu chưa.
                        if (targetPlayer.IsInGame)
                        {
                            sender.Send(new SocketData(SocketCommand.NOTIFY, "This player is currently in a match.", Point.Empty));
                            LogToManagementForm($"[CHALLENGE FAILED]: {sender.Username} challenged in-game {targetUsername}", Color.Orange);
                            break;
                        }
                        // Gửi yêu cầu thách đấu đến người chơi mục tiêu.
                        targetPlayer.Send(new SocketData(SocketCommand.INCOMING_CHALLENGE, sender.Username, Point.Empty));
                        LogToManagementForm($"[CHALLENGE]: {sender.Username} challenged {targetUsername}", Color.Blue);
                        break;
                    }

                // Xử lý phản hồi của client đối với một lời thách đấu.
                case SocketCommand.CHALLENGE_RESPONSE:
                    {
                        string[] parts = request.Message.Split('|');
                        string challengerName = parts[0];
                        string response = parts[1];
                        ClientHandler challenger = null;
                        // Tìm người chơi đã thách đấu trong danh sách đã đăng nhập
                        if (loggedInUsers.TryGetValue(challengerName, out challenger))
                        {
                            // challenger đã được tìm thấy
                        }
                        else
                        {
                            LogToManagementForm($"[CHALLENGE RESPONSE ERROR]: Challenger {challengerName} is null or disconnected.", Color.Red);
                            break;
                        }

                        if (response == "Accepted")
                        {
                            // Tạo một phòng game mới nếu lời thách đấu được chấp nhận.
                            GameRoom newRoom = new GameRoom(challenger, sender, this); ;
                            lock (gameRoomsLock) { gameRooms.Add(newRoom); }

                            // Đặt cờ IsInGame thành true cho cả hai người chơi khi trận đấu bắt đầu.
                            challenger.IsInGame = true;
                            sender.IsInGame = true;

                            // Phát sóng cập nhật danh sách người chơi vì giờ họ đã vào game.
                            BroadcastPlayerListUpdateToAllExcept(null);
                            LogToManagementForm($"[GAME STARTED - Challenge]: {challenger.Username} vs {sender.Username}", Color.DarkBlue);
                        }
                        else // Thách đấu bị từ chối.
                        {
                            challenger.Send(new SocketData(SocketCommand.CHALLENGE_DECLINED, $"{sender.Username} has declined your invitation.", Point.Empty));
                            LogToManagementForm($"[CHALLENGE DECLINED]: {sender.Username} declined {challengerName}", Color.DarkGray);
                        }
                        break;
                    }

                // Xử lý yêu cầu của client để tìm một trận đấu ngẫu nhiên.
                case SocketCommand.FIND_GAME:
                    // Logic trong FindGameFor sẽ xử lý việc tạo GameRoom và đặt cờ IsInGame cho người chơi.
                    FindGameFor(sender);
                    break;
                // Xử lý yêu cầu của client để hủy tìm một trận đấu ngẫu nhiên.
                case SocketCommand.CANCEL_FIND_GAME:
                    lock (this) // Khóa 'this' vì 'waitingPlayer' là thành viên của lớp Server.
                    {
                        if (waitingPlayer == sender)
                        {
                            waitingPlayer = null; // Hủy bỏ người chơi khỏi hàng đợi
                            sender.Send(new SocketData(SocketCommand.NOTIFY, "Matchmaking has been cancelled.", Point.Empty));
                            LogToManagementForm($"[MATCHMAKING]: {sender.Username ?? sender.ClientAddress} cancelled random game search.", Color.LightGray);
                        }
                        else
                        {
                            // Nếu người chơi không ở trong hàng đợi (ví dụ: đã tìm thấy trận, hoặc chưa tìm)
                            sender.Send(new SocketData(SocketCommand.NOTIFY, "You are not in the matchmaking queue.", Point.Empty));
                        }
                    }
                    // Không cần BroadcastPlayerListUpdateToAllExcept ở đây vì trạng thái waitingPlayer không ảnh hưởng đến danh sách hiển thị cho người khác.
                    break;

                // Xử lý một nước đi (điểm) được gửi từ client trong game.
                case SocketCommand.SEND_POINT:
                    // Đảm bảo người gửi đang trong một trận đấu và phòng game tương ứng tồn tại.
                    if (sender.IsInGame && currentRoom != null)
                    {
                        currentRoom.ProcessMove(request.Point, sender);
                        // Tùy chọn: Ghi log các nước đi thực tế để gỡ lỗi.
                        // LogToManagementForm($"[MOVE]: {sender.Username} -> ({request.Point.X},{request.Point.Y})", Color.DimGray);
                    }
                    else
                    {
                        // Thông báo cho client rằng họ không thể thực hiện nước đi khi không trong trận đấu.
                        sender.Send(new SocketData(SocketCommand.NOTIFY, "You cannot make a move when not in a game!", Point.Empty));
                        LogToManagementForm($"[INVALID MOVE]: {sender.Username} tried to move but not in game (IsInGame:{sender.IsInGame}, RoomNull:{currentRoom == null})", Color.OrangeRed);
                    }
                    break;

                // Xử lý các yêu cầu liên quan đến kết thúc trận đấu (hết giờ, đầu hàng, kết thúc game).
                case SocketCommand.TIME_OUT:
                case SocketCommand.SURRENDER:
                    // GameRoom sẽ tự gọi HandleTimeout/HandleSurrender và sau đó gọi NotifyGameEnd
                    if (sender.IsInGame && currentRoom != null)
                    {
                        // Gọi phương thức xử lý trong GameRoom, nó sẽ cập nhật stats và gọi NotifyGameEnd
                        if (request.Command == SocketCommand.TIME_OUT) currentRoom.HandleTimeout(sender);
                        else if (request.Command == SocketCommand.SURRENDER) currentRoom.HandleSurrender(sender);
                    }
                    else
                    {
                        sender.Send(new SocketData(SocketCommand.NOTIFY, $"Invalid {request.Command} request. You are not currently in a game.", Point.Empty));
                        LogToManagementForm($"[INVALID REQUEST]: {sender.Username} sent {request.Command} but not in game.", Color.OrangeRed);
                    }
                    break;
                case SocketCommand.END_GAME:
                    break;
                case SocketCommand.QUIT:
                    GameRoom roomWhenQuitting = null;
                    lock (gameRoomsLock)
                    {
                        roomWhenQuitting = gameRooms.FirstOrDefault(r => r.HasPlayer(sender));
                    }

                    if (roomWhenQuitting != null)
                    {
                        ClientHandler opponent = roomWhenQuitting.GetOpponent(sender);

                        // Cập nhật stats: Người thoát thua, đối thủ thắng
                        if (!string.IsNullOrEmpty(sender.Username))
                        {
                            db.UpdateUserGameStats(sender.Username, false); // Người thoát thua
                        }

                        if (opponent != null && opponent.IsConnected)
                        {
                            if (!string.IsNullOrEmpty(opponent.Username))
                            {
                                db.UpdateUserGameStats(opponent.Username, true); // Đối thủ thắng
                            }
                            opponent.Send(new SocketData(SocketCommand.OPPONENT_QUIT, $"{sender.Username ?? sender.ClientAddress} has left the game! You win by forfeit.", Point.Empty));
                        }
                        else
                        {
                            LogToManagementForm($"[OPPONENT QUIT]: {sender.Username ?? sender.ClientAddress} left game (opponent already disconnected/offline or no opponent).", Color.DarkRed);
                        }
                        // CHÚ Ý: Sau khi xử lý cập nhật stats và thông báo cho đối thủ,
                        // chúng ta cần gọi NotifyGameEnd để xóa phòng và reset cờ IsInGame cho cả hai.
                        NotifyGameEnd(roomWhenQuitting, (opponent != null ? opponent.Username : null), sender.Username);
                    }
                    else
                    {
                        // Nếu client QUIT nhưng không ở trong game (ở sảnh chờ hoặc hàng đợi)
                        lock (this)
                        {
                            if (waitingPlayer == sender)
                            {
                                waitingPlayer = null;
                                LogToManagementForm($"[MATCHMAKING]: {sender.Username ?? sender.ClientAddress} removed from queue (disconnected).", Color.LightGray);
                            }
                        }
                        LogToManagementForm($"[CLIENT DISCONNECTED]: {sender.Username ?? sender.ClientAddress} (from lobby)", Color.Orange);
                    }
                        break;
                // Xử lý tin nhắn trò chuyện trong game.
                // Lệnh này giờ CHỈ DÀNH CHO CHAT TRONG GAME.
                case SocketCommand.SEND_MESSAGE:
                    {
                        // Kiểm tra nếu người gửi đang trong game.
                        if (sender.IsInGame)
                        {
                            if (currentRoom != null) // Đảm bảo có phòng game tương ứng.
                            {
                                currentRoom.ProcessChatMessage(sender, request.Message);
                                LogToManagementForm($"[IN-GAME CHAT][{sender.Username}]: {request.Message}", Color.Purple);
                            }
                            else
                            {
                                // Lỗi: client.IsInGame là true nhưng không tìm thấy phòng. (Cho thấy trạng thái không đồng bộ)
                                LogToManagementForm($"[CHAT ERROR]: {sender.Username} sent in-game chat but no active room found. Content: {request.Message}", Color.Red);
                                sender.Send(new SocketData(SocketCommand.NOTIFY, "Chat error: You appear to be in a game, but no active room was found. Please try reconnecting.", Point.Empty));
                            }
                        }
                        else
                        {
                            // Nếu client không trong game, lệnh SEND_MESSAGE này không phù hợp cho chat sảnh chờ.
                            // Đây có thể là do client cũ gửi lệnh sai hoặc lỗi logic.
                            LogToManagementForm($"[CHAT ERROR]: {sender.Username} sent SEND_MESSAGE when not in game. Content: {request.Message}", Color.OrangeRed);
                            sender.Send(new SocketData(SocketCommand.NOTIFY, "Invalid chat command for your current state.", Point.Empty));
                        }
                        break;
                    }

                // Lệnh mới để xử lý tin nhắn trò chuyện ở sảnh chờ (từ client).
                case SocketCommand.LOBBY_CHAT_MESSAGE_SENT:
                    {
                        // Kiểm tra nếu người gửi KHÔNG trong game (đảm bảo họ đang ở sảnh chờ).
                        if (!sender.IsInGame)
                        {
                            BroadcastLobbyChatMessage(sender, request.Message); // Phát sóng tin nhắn tới các client khác trong sảnh chờ.
                            LogToManagementForm($"[LOBBY CHAT][{sender.Username}]: {request.Message}", Color.Blue);
                        }
                        else
                        {
                            // Lỗi: client gửi LOBBY_CHAT_MESSAGE_SENT khi đang trong game.
                            LogToManagementForm($"[CHAT ERROR]: {sender.Username} sent LOBBY_CHAT when in game. Content: {request.Message}", Color.OrangeRed);
                            sender.Send(new SocketData(SocketCommand.NOTIFY, "Chat error: You are in a game, cannot send lobby chat.", Point.Empty));
                        }
                        break;
                    }

                // Trường hợp mặc định cho các lệnh không xác định hoặc không được hỗ trợ.
                default:
                    LogToManagementForm($"[UNKNOWN CMD]: {sender.Username ?? sender.ClientAddress} sent {request.Command} with msg '{request.Message}'", Color.DarkGray);
                    sender.Send(new SocketData(SocketCommand.NOTIFY, "Invalid command.", Point.Empty));
                    break;
            }
        }

        /// <summary>
        /// Tìm kiếm và ghép cặp cho một người chơi đang tìm trận ngẫu nhiên.
        /// </summary>
        /// <param name="player">Người chơi yêu cầu tìm trận.</param>
        private void FindGameFor(ClientHandler player)
        {
            // Khóa đối tượng 'this' để đảm bảo an toàn luồng khi xử lý 'waitingPlayer'.
            lock (this)
            {
                // Nếu người chơi đã là người đang chờ trong hàng đợi, không cần làm gì nữa.
                if (waitingPlayer == player)
                {
                    player.Send(new SocketData(SocketCommand.NOTIFY, "You are already in the matchmaking queue.", Point.Empty));
                    LogToManagementForm($"[MATCHMAKING]: {player.Username} already in queue.", Color.LightGray);
                    return;
                }

                // Trước khi thêm người chơi vào hàng đợi, kiểm tra xem họ đã ở trong một trận đấu chưa.
                // Việc này cần được khóa `gameRoomsLock` để truy cập danh sách phòng game một cách an toàn.
                lock (gameRoomsLock)
                {
                    if (gameRooms.Any(r => r.HasPlayer(player)))
                    {
                        player.Send(new SocketData(SocketCommand.NOTIFY, "You are already in another game.", Point.Empty));
                        LogToManagementForm($"[MATCHMAKING FAILED]: {player.Username} tried to find game but already in match (found in gameRooms).", Color.Orange);
                        return;
                    }
                }

                // Kiểm tra thêm cờ IsInGame của người chơi hiện tại để đảm bảo tính nhất quán.
                if (player.IsInGame)
                {
                    player.Send(new SocketData(SocketCommand.NOTIFY, "You are already in another game.", Point.Empty));
                    LogToManagementForm($"[MATCHMAKING FAILED]: {player.Username} IsInGame flag is true.", Color.Orange);
                    return;
                }

                // Nếu không có người chơi nào đang chờ, đặt người chơi hiện tại vào hàng đợi.
                if (waitingPlayer == null)
                {
                    waitingPlayer = player; // Đặt người chơi này là người đang chờ.
                    player.Send(new SocketData(SocketCommand.WAITING_FOR_PLAYER, "Waiting for another player...", Point.Empty));
                    LogToManagementForm($"[MATCHMAKING]: {player.Username} is waiting for a player.", Color.LightSkyBlue);
                }
                else
                {
                    // Nếu đã có một người chơi đang chờ, ghép cặp họ và tạo một phòng game mới.
                    GameRoom newRoom = new GameRoom(waitingPlayer, player, this);
                    lock (gameRoomsLock) { gameRooms.Add(newRoom); }

                    // ĐẶT CỜ ISINGAME THÀNH TRUE CHO CẢ HAI NGƯỜI CHƠI, báo hiệu họ đang trong trận.
                    waitingPlayer.IsInGame = true;
                    player.IsInGame = true;

                    waitingPlayer = null; // Xóa người chơi đang chờ khỏi hàng đợi.

                    // Cập nhật danh sách người chơi cho tất cả các client để phản ánh trạng thái mới.
                    BroadcastPlayerListUpdateToAllExcept(null);
                    LogToManagementForm($"[GAME STARTED - Find Game]: {newRoom.Player1Username} vs {newRoom.Player2Username}", Color.DarkBlue);
                }
            }
        }
        public void NotifyGameEnd(GameRoom room, string winnerUsername, string loserUsername)
        {
            // Tìm và xóa phòng game.
            lock (gameRoomsLock)
            {
                if (gameRooms.Contains(room))
                {
                    gameRooms.Remove(room);
                }
            }

            // Đặt lại cờ IsInGame cho cả hai người chơi
            ClientHandler player1 = room.GetPlayer1Handler();
            ClientHandler player2 = room.GetPlayer2Handler();

            if (player1 != null)
            {
                player1.IsInGame = false;
            }
            if (player2 != null)
            {
                player2.IsInGame = false;
            }

            // Cập nhật danh sách người chơi cho tất cả client
            BroadcastPlayerListUpdateToAllExcept(null);
        }

        /// <summary>
        /// Lấy danh sách những người chơi đang online và KHÔNG ở trong một trận đấu (tức là đang ở sảnh chờ).
        /// </summary>
        /// <returns>Một chuỗi tên người dùng của các người chơi, cách nhau bởi dấu '|'.</returns>
        private string GetPlayerListMessage()
        {
            List<string> onlinePlayers;
            // Lấy danh sách người dùng đã đăng nhập và đang ở sảnh chờ
            onlinePlayers = loggedInUsers.Where(entry => !entry.Value.IsInGame && entry.Value.IsConnected)
                                         .Select(entry => entry.Key) // Lấy username từ Key của dictionary
                                         .ToList();
            return string.Join("|", onlinePlayers);
        }

        /// <summary>
        /// Gửi thông tin cập nhật danh sách người chơi đến tất cả các client đã đăng nhập.
        /// </summary>
        /// <param name="excludedClient">Một client tùy chọn không cần nhận bản tin này (thường là client vừa gây ra sự kiện).</param>
        private void BroadcastPlayerListUpdateToAllExcept(ClientHandler excludedClient)
        {
            string playerListMessage = GetPlayerListMessage(); // Lấy danh sách người chơi cập nhật.
            var dataToSend = new SocketData(SocketCommand.PLAYER_LIST_UPDATE, playerListMessage, Point.Empty);

            // Duyệt qua loggedInUsers để gửi cập nhật
            foreach (var entry in loggedInUsers)
            {
                var client = entry.Value;
                if (client != excludedClient && client.IsConnected) // Chỉ gửi cho client còn kết nối và không phải client bị loại trừ
                {
                    try
                    {
                        client.Send(dataToSend); // Gửi dữ liệu cập nhật.
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error sending player list update to {client.Username ?? client.ClientAddress}: {ex.Message}");
                        LogToManagementForm($"[ERROR]: Failed to send player list to {client.Username ?? client.ClientAddress}: {ex.Message}", Color.Red);
                        // Lưu ý: Việc xóa client ngay lập tức trong vòng lặp có thể gây ra ConcurrentModificationException.
                        // Tốt hơn là thu thập các client cần xóa và xóa chúng sau khi vòng lặp kết thúc.
                        // Hoặc dựa vào RemoveClient để xử lý ngắt kết nối.
                    }
                }
            }
        }

        /// <summary>
        /// Phát sóng một tin nhắn trò chuyện từ người gửi đến tất cả các client khác trong sảnh chờ (những người không trong game).
        /// </summary>
        /// <param name="sender">Client đã gửi tin nhắn.</param>
        /// <param name="message">Nội dung tin nhắn trò chuyện.</param>
        private void BroadcastLobbyChatMessage(ClientHandler sender, string message)
        {
            // Định dạng tin nhắn để hiển thị: "Tên người dùng: Nội dung tin nhắn".
            // Server sẽ gửi định dạng này, client sẽ phân tích và căn chỉnh.
            string formattedMessage = $"[{sender.Username}]: {message}";
            var dataToSend = new SocketData(SocketCommand.CHAT_MESSAGE, formattedMessage, Point.Empty);

            // Duyệt qua loggedInUsers để gửi tin nhắn chat
            foreach (var entry in loggedInUsers)
            {
                var client = entry.Value;
                // Gửi tới tất cả client đang online, KHÔNG phải người gửi, chưa trong game và còn kết nối.
                if (client != sender && !client.IsInGame && client.IsConnected)
                {
                    try
                    {
                        client.Send(dataToSend); // Gửi tin nhắn trò chuyện.
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error sending lobby chat to {client.Username ?? client.ClientAddress}: {ex.Message}");
                        LogToManagementForm($"[ERROR]: Failed to send lobby chat to {client.Username ?? client.ClientAddress}: {ex.Message}", Color.Red);
                    }
                }
            }
        }

        /// <summary>
        /// Lấy danh sách tên người dùng của tất cả các người chơi đang online (đã đăng nhập và kết nối).
        /// </summary>
        /// <returns>Một List các chuỗi, mỗi chuỗi là Username của người chơi online.</returns>
        public List<string> GetOnlineUsernames()
        {
            // Lấy từ loggedInUsers để đảm bảo chỉ những người đã đăng nhập mới được tính là online
            return loggedInUsers.Keys.ToList();
        }

        /// <summary>
        /// Lấy thông tin về các phòng game hiện đang hoạt động.
        /// </summary>
        /// <returns>Một List các chuỗi, mỗi chuỗi mô tả một cặp đang chơi (ví dụ: "Player1 vs Player2").</returns>
        public List<string> GetActiveGameRoomsInfo()
        {
            lock (gameRoomsLock)
            {
                // Lọc ra các phòng game có cả hai người chơi và tạo chuỗi mô tả.
                return gameRooms.Where(r => r.Player1Username != null && r.Player2Username != null)
                                 .Select(r => $"{r.Player1Username} vs {r.Player2Username}").ToList();
            }
        }

        /// <summary>
        /// Gửi một thông báo từ server đến tất cả các client đang online và trong Lobby (không trong game).
        /// </summary>
        /// <param name="message">Nội dung thông báo.</param>
        public void SendServerAnnouncement(string message)
        {
            var dataToSend = new SocketData(SocketCommand.SERVER_ANNOUNCE, message, Point.Empty);
            // Duyệt qua loggedInUsers để gửi thông báo
            foreach (var entry in loggedInUsers)
            {
                var client = entry.Value;
                // Gửi tới tất cả client đang online, KHÔNG trong game và còn kết nối.
                if (!client.IsInGame && client.IsConnected)
                {
                    try
                    {
                        client.Send(dataToSend); // Gửi thông báo của server.
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error sending server announcement to {client.Username ?? client.ClientAddress}: {ex.Message}");
                        LogToManagementForm($"[ERROR]: Failed to send server announcement to {client.Username ?? client.ClientAddress}: {ex.Message}", Color.Red);
                    }
                }
            }
            LogToManagementForm($"[SERVER-ANNOUNCE]: {message}", Color.DarkGreen); // Ghi log thông báo vào form quản lý.
        }

        /// <summary>
        /// Xóa một client khỏi danh sách quản lý của server khi họ ngắt kết nối.
        /// Phương thức này cũng xử lý việc kết thúc game nếu client đó đang trong một trận đấu.
        /// </summary>
        /// <param name="client">Client cần được xóa.</param>
        public void RemoveClient(ClientHandler client)
        {
            // Đặt cờ IsConnected thành false ngay lập tức để báo hiệu client đã ngắt kết nối.
            // Điều này cũng sẽ giúp các luồng khác (ví dụ: listen thread của client đó) thoát một cách duyên dáng.
            client.IsConnected = false;

            // Đảm bảo cờ IsInGame của client bị xóa cũng được reset.
            // Đây là một lớp bảo vệ cuối cùng, phòng trường hợp client thoát đột ngột mà không qua logic kết thúc game chính.
            client.IsInGame = false;

            // Xóa client khỏi danh sách các client đang được quản lý.
            lock (clientsLock)
            {
                clients.Remove(client);
            }

            // XÓA NGƯỜI DÙNG KHỎI DANH SÁCH ĐÃ ĐĂNG NHẬP
            if (!string.IsNullOrEmpty(client.Username))
            {
                ClientHandler removedClient;
                if (loggedInUsers.TryRemove(client.Username, out removedClient))
                {
                    LogToManagementForm($"[LOGOUT]: User '{client.Username}' logged out/disconnected.", Color.Orange);
                }
                else
                {
                    LogToManagementForm($"[LOGOUT ERROR]: Could not remove '{client.Username}' from loggedInUsers dictionary. Already removed or not found.", Color.Red);
                }
            }

            Console.WriteLine($"A client ({client.Username ?? client.ClientAddress}) has disconnected.");
            // Cập nhật danh sách người chơi cho tất cả các client còn lại để phản ánh sự ngắt kết nối này.
            // Luôn broadcast danh sách người chơi sau khi một client ngắt kết nối
            // để các client khác luôn có danh sách người chơi online chính xác.
            BroadcastPlayerListUpdateToAllExcept(null);
        }
    }
}
