using CaroGameLibrary;
using CaroGameLibrary.Constant; // Đảm bảo thư viện hằng số được sử dụng
using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace CaroGameClient.Forms
{
    /// <summary>
    /// Form sảnh chờ chính của game, nơi người dùng có thể thấy danh sách người chơi đang online,
    /// thách đấu người chơi khác, tìm trận ngẫu nhiên, và trò chuyện ở sảnh chờ.
    /// </summary>
    public partial class MenuForm : Form
    {
        /// <summary>
        /// Đối tượng Client chính để quản lý kết nối và giao tiếp với server.
        /// </summary>
        private readonly Client client;

        /// <summary>
        /// Tên người dùng của client hiện tại đã đăng nhập vào hệ thống.
        /// </summary>
        private readonly string clientUsername;

        /// <summary>
        /// Delegate để cập nhật RichTextBox hiển thị tin nhắn chat một cách an toàn từ các luồng khác.
        /// Thêm tham số HorizontalAlignment để kiểm soát căn chỉnh.
        /// </summary>
        private delegate void UpdateChatDisplayDelegate(string message, Color color, bool bold, HorizontalAlignment alignment);

        /// <summary>
        /// Hàm khởi tạo của MenuForm.
        /// Khởi tạo các thành phần giao diện, thiết lập client và tên người dùng,
        /// và bắt đầu lắng nghe các gói tin từ server.
        /// </summary>
        /// <param name="client">Đối tượng client đã được kết nối và đăng nhập thành công.</param>
        /// <param name="username">Tên người dùng của client này.</param>
        public MenuForm(Client client, string username)
        {
            InitializeComponent(); // Khởi tạo các thành phần UI tự động tạo.
            this.client = client; // Gán đối tượng client.
            this.clientUsername = username; // Gán tên người dùng.

            // Đặt tiêu đề của form để hiển thị tên người dùng.
            this.Text = $"Caro Game - Welcome, {this.clientUsername}";

            // Đăng ký sự kiện FormClosing để đảm bảo kết nối được đóng đúng cách khi người dùng đóng form.
            this.FormClosing += MenuForm_FormClosing;

            // Đăng ký sự kiện KeyPress cho ô nhập chat để gửi tin khi nhấn Enter.
            this.txtLobbyMessage.KeyPress += new KeyPressEventHandler(TxtLobbyMessage_KeyPress);

            // Bắt đầu một luồng riêng biệt để liên tục lắng nghe các gói tin từ server.
            Listen();

            // Gửi yêu cầu lấy danh sách người chơi hiện đang online ngay khi form được khởi tạo,
            // để cập nhật ListBox người chơi.
            client.Send(new SocketData(SocketCommand.GET_PLAYER_LIST, "", Point.Empty));
        }

        /// <summary>
        /// Xử lý sự kiện khi người dùng nhấn nút "Challenge".
        /// Gửi một lời thách đấu đến người chơi được chọn trong danh sách.
        /// </summary>
        /// <param name="sender">Đối tượng gửi sự kiện (Button).</param>
        /// <param name="e">Tham số sự kiện.</param>
        private void btnChallenge_Click(object sender, EventArgs e)
        {
            // Kiểm tra xem người dùng đã chọn một người chơi trong ListBox chưa.
            if (lstPlayers.SelectedItem == null)
            {
                MessageBox.Show("Please select a player to challenge.", "Notification", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string targetUsername = lstPlayers.SelectedItem.ToString(); // Lấy tên người dùng của người được chọn.
            // Gửi lệnh CHALLENGE_PLAYER đến server, kèm theo tên người dùng mục tiêu.
            client.Send(new SocketData(SocketCommand.CHALLENGE_PLAYER, targetUsername, Point.Empty));
            // Hiển thị thông báo cho người dùng rằng lời thách đấu đã được gửi.
            MessageBox.Show($"Challenge sent to {targetUsername}. Please wait for a response.", "Challenge Sent", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        /// <summary>
        /// Tạo và bắt đầu một luồng (Thread) riêng để lắng nghe dữ liệu từ server.
        /// Luồng này là cho MenuForm, chịu trách nhiệm nhận các cập nhật sảnh chờ.
        /// </summary>
        private void Listen()
        {
            Thread listenThread = new Thread(() =>
            {
                while (true) // Vòng lặp vô hạn, luồng này sẽ chỉ dừng khi ứng dụng đóng hoàn toàn hoặc client bị đóng.
                {
                    try
                    {
                        SocketData data = client.Receive();
                        if (data != null)
                        {
                            ProcessData(data); // Xử lý dữ liệu trên luồng UI thông qua Invoke.
                        }
                        else
                        {
                            // Nếu client.Receive() trả về null, điều này có nghĩa là kết nối đã bị đóng.
                            // Đây có thể là do server tắt, hoặc client tự ngắt (Log Out/Exit).
                            // Thông báo cho người dùng và quay về màn hình đăng nhập.
                            if (this.InvokeRequired) this.Invoke((MethodInvoker)(() => MessageBox.Show("Lost connection to server. Please log in again.", "Connection Lost", MessageBoxButtons.OK, MessageBoxIcon.Error)));
                            else MessageBox.Show("Lost connection to server. Please log in again.", "Connection Lost", MessageBoxButtons.OK, MessageBoxIcon.Error);

                            if (this.InvokeRequired) this.Invoke((MethodInvoker)(() =>
                            {
                                // Đảm bảo client được đóng sạch sẽ
                                client.Close();
                                // Quay về LoginForm
                                Application.Restart(); // Hoặc LoginForm newForm = new LoginForm(); newForm.Show(); this.Close();
                            }));
                            else
                            {
                                client.Close();
                                Application.Restart();
                            }
                            break; // Thoát vòng lặp lắng nghe
                        }
                    }
                    catch (System.IO.IOException ex) // Bắt lỗi mất kết nối cụ thể
                    {
                        Console.WriteLine($"MenuForm Listen Thread IO Error: {ex.Message}");
                        if (this.InvokeRequired) this.Invoke((MethodInvoker)(() => MessageBox.Show("Lost connection to server. Please log in again.", "Connection Lost", MessageBoxButtons.OK, MessageBoxIcon.Error)));
                        else MessageBox.Show("Lost connection to server. Please log in again.", "Connection Lost", MessageBoxButtons.OK, MessageBoxIcon.Error);

                        if (this.InvokeRequired) this.Invoke((MethodInvoker)(() =>
                        {
                            client.Close();
                            Application.Restart();
                        }));
                        else
                        {
                            client.Close();
                            Application.Restart();
                        }
                        break;
                    }
                    catch (ObjectDisposedException ex) // Bắt lỗi khi cố gắng truy cập đối tượng đã bị Dispose (ví dụ: client đã đóng)
                    {
                        Console.WriteLine($"MenuForm Listen Thread ObjectDisposedException: {ex.Message}");
                        // Điều này là bình thường nếu client đã được đóng một cách duyên dáng (ví dụ, khi đăng xuất)
                        break; // Thoát luồng
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"MenuForm Listen Thread Error: {ex.Message}");
                        if (this.InvokeRequired) this.Invoke((MethodInvoker)(() => MessageBox.Show($"An unexpected error occurred: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)));
                        else MessageBox.Show($"An unexpected error occurred: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);

                        if (this.InvokeRequired) this.Invoke((MethodInvoker)(() =>
                        {
                            client.Close();
                            Application.Restart();
                        }));
                        else
                        {
                            client.Close();
                            Application.Restart();
                        }
                        break;
                    }
                }
                Console.WriteLine("MenuForm Listen Thread Exited."); // Log khi luồng thoát
            });
            listenThread.IsBackground = true;
            listenThread.Start();
        }

        /// <summary>
        /// Xử lý các gói tin nhận được từ server dựa trên loại lệnh (SocketCommand).
        /// Tất cả các thao tác cập nhật UI đều được thực hiện thông qua Invoke để đảm bảo an toàn luồng.
        /// </summary>
        /// <param name="data">Đối tượng SocketData chứa lệnh và dữ liệu từ server.</param>
        private void ProcessData(SocketData data)
        {
            // Sử dụng Invoke để đảm bảo tất cả các thao tác trên UI được thực hiện trên luồng chính của UI,
            // tránh các lỗi cross-thread (lỗi truy cập UI từ luồng không phải UI).
            this.Invoke((MethodInvoker)(() =>
            {
                switch (data.Command)
                {
                    case SocketCommand.PLAYER_LIST_UPDATE:
                        // Cập nhật danh sách người chơi trong ListBox.
                        lstPlayers.Items.Clear(); // Xóa các mục hiện có.
                        // Chia chuỗi tin nhắn thành các tên người dùng (tách bởi '|').
                        string[] players = data.Message.Split(new char[] { '|' }, StringSplitOptions.RemoveEmptyEntries);
                        foreach (string playerUsername in players)
                        {
                            // Lọc để không hiển thị tên của chính mình trong danh sách người chơi để thách đấu.
                            if (!string.IsNullOrEmpty(playerUsername) && playerUsername != this.clientUsername)
                            {
                                lstPlayers.Items.Add(playerUsername); // Thêm tên người chơi vào ListBox.
                            }
                        }
                        break;

                    case SocketCommand.INCOMING_CHALLENGE:
                        // Khi nhận được lời thách đấu từ server.
                        // Hiển thị hộp thoại hỏi người dùng có chấp nhận lời mời không.
                        var result = MessageBox.Show($"{data.Message} has challenged you to a match. Do you accept?", "Incoming Challenge", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                        // Chuẩn bị phản hồi: gửi tên người thách đấu và phản hồi ("Accepted" hoặc "Declined").
                        string responseMsg = $"{data.Message}|{(result == DialogResult.Yes ? "Accepted" : "Declined")}";
                        client.Send(new SocketData(SocketCommand.CHALLENGE_RESPONSE, responseMsg, Point.Empty));
                        break;

                    case SocketCommand.CHALLENGE_DECLINED:
                        // Hiển thị thông báo khi lời mời thách đấu bị từ chối.
                        MessageBox.Show(data.Message, "Challenge Declined", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        break;

                    case SocketCommand.WAITING_FOR_PLAYER:
                        // Hiển thị thông báo đang chờ người chơi khác từ server (khi tìm trận ngẫu nhiên).
                        lblTitle.Text = data.Message; // Cập nhật tiêu đề hiển thị trạng thái.
                        break;

                    case SocketCommand.START_GAME:
                        // Khi server gửi lệnh bắt đầu game (có nghĩa là đã tìm được đối thủ hoặc chấp nhận thách đấu).
                        // Khôi phục lại giao diện sảnh chờ về trạng thái ban đầu.
                        lblTitle.Text = "Online Players"; // Đặt lại tiêu đề.
                        btnChallenge.Enabled = true;      // Kích hoạt lại nút thách đấu.
                        btnFindRandom.Enabled = true;     // Kích hoạt lại nút tìm trận ngẫu nhiên.

                        // Tạo và hiển thị form phòng game mới.
                        // Truyền đối tượng client, dữ liệu START_GAME và tên người dùng hiện tại.
                        GameRoomForm gameRoom = new GameRoomForm(this.client, data, this.clientUsername, this);
                        this.Hide(); // Ẩn form sảnh chờ để form game hiển thị.
                        gameRoom.ShowDialog(); // Hiển thị form game và block luồng UI cho đến khi form game đóng.

                        // Sau khi trận đấu kết thúc (form game đóng), form sảnh chờ sẽ tự động hiện lại.
                        this.Show();
                        // Gửi yêu cầu cập nhật lại danh sách người chơi sau khi kết thúc game.
                        client.Send(new SocketData(SocketCommand.GET_PLAYER_LIST, "", Point.Empty));
                        break;

                    case SocketCommand.CHAT_MESSAGE:
                        // Nhận tin nhắn chat từ một client khác trong sảnh chờ.
                        // Tin nhắn đã được định dạng trên server (ví dụ: "[Username]: Message").
                        string fullMessage = data.Message;
                        string senderName = "";
                        string chatContent = fullMessage;

                        // Tìm vị trí của dấu hai chấm đầu tiên để phân tách tên người gửi và nội dung
                        int firstColonIndex = fullMessage.IndexOf(':');
                        if (firstColonIndex != -1)
                        {
                            senderName = fullMessage.Substring(0, firstColonIndex).Trim();
                            chatContent = fullMessage.Substring(firstColonIndex + 1).Trim();
                        }

                        // Kiểm tra xem tin nhắn có phải của chính mình không (dựa trên tên người gửi)
                        // Bỏ qua ký tự '[' và ']' ở đầu tên người gửi từ server nếu có.
                        bool isMyMessageInLobby = senderName.Replace("[", "").Replace("]", "") == $"[{this.clientUsername}]".Replace("[", "").Replace("]", "");

                        // Cập nhật hiển thị chat với màu và căn chỉnh phù hợp.
                        // Tin nhắn của mình: màu xanh dương, in đậm, căn phải.
                        // Tin nhắn người khác: màu đen, không in đậm, căn trái.
                        if (isMyMessageInLobby)
                        {
                            // Tin nhắn của mình sẽ được căn phải
                            // senderName đã có dạng "[Username]", nên chỉ cần đưa vào chuỗi
                            UpdateLobbyChatDisplay($"{chatContent} :[{senderName.Replace("[", "").Replace("]", "")}]", Color.Blue, true, HorizontalAlignment.Right);
                        }
                        else
                        {
                            // Tin nhắn từ người chơi khác sẽ được căn trái
                            // Đảm bảo senderName luôn có dấu ngoặc vuông nếu chưa có
                            if (!senderName.StartsWith("[") || !senderName.EndsWith("]"))
                            {
                                senderName = $"[{senderName}]"; // Thêm dấu ngoặc nếu thiếu
                            }
                            UpdateLobbyChatDisplay($"{senderName}: {chatContent}", Color.Black, false, HorizontalAlignment.Left);
                        }

                        break;

                    case SocketCommand.SERVER_ANNOUNCE:
                        // Nhận thông báo từ server (thông báo chung) và hiển thị trong khung chat sảnh chờ.
                        // Hiển thị tin nhắn server màu đỏ và in đậm, căn trái.
                        // Giữ nguyên định dạng [SERVER]: Message vì đây là thông báo hệ thống.
                        UpdateLobbyChatDisplay($"[SERVER]: {data.Message}", Color.Red, true, HorizontalAlignment.Left);
                        break;

                    case SocketCommand.NOTIFY:
                        // Nhận một thông báo chung từ server (ví dụ: lỗi, cảnh báo).
                        MessageBox.Show(data.Message, "Notification", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        if (data.Message.Contains("Matchmaking has been cancelled")) // Dùng một phần của thông báo xác nhận từ server
                        {
                            lblTitle.Text = "Online Players";
                            btnChallenge.Enabled = true;
                            btnFindRandom.Enabled = true;
                            btnCancelFindGame.Visible = false; // Đảm bảo nút hủy được ẩn đi
                        }
                        break;
                }
            }));
        }

        /// <summary>
        /// Xử lý sự kiện khi người dùng đóng form.
        /// Đảm bảo kết nối client đến server được đóng một cách duyên dáng.
        /// </summary>
        /// <param name="sender">Đối tượng gửi sự kiện.</param>
        /// <param name="e">Tham số sự kiện FormClosingEventArgs.</param>
        private void MenuForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            // Gửi lệnh QUIT đến server để thông báo rằng client đang ngắt kết nối.
            // Điều này cho phép server xử lý việc ngắt kết nối một cách sạch sẽ.
            client.Send(new SocketData(SocketCommand.QUIT, "", Point.Empty));
            client.Close(); // Đóng kết nối TCP của client.
        }

        /// <summary>
        /// Xử lý sự kiện khi người dùng nhấn nút "Find Random Game".
        /// Gửi yêu cầu tìm trận ngẫu nhiên lên server và cập nhật giao diện chờ đợi.
        /// </summary>
        /// <param name="sender">Đối tượng gửi sự kiện (Button).</param>
        /// <param name="e">Tham số sự kiện.</param>
        private void btnFindRandom_Click(object sender, EventArgs e)
        {
            // Gửi yêu cầu tìm trận ngẫu nhiên lên server.
            client.Send(new SocketData(SocketCommand.FIND_GAME, "", Point.Empty));

            // Cập nhật giao diện để báo cho người dùng biết họ đang chờ đối thủ.
            lblTitle.Text = "Finding an opponent...";
            btnChallenge.Enabled = false; // Tạm thời vô hiệu hóa nút thách đấu.
            btnFindRandom.Enabled = false; // Tạm thời vô hiệu hóa nút tìm trận ngẫu nhiên.

            btnCancelFindGame.Visible = true;
        }

        // Xử lý sự kiện khi người dùng nhấn nút "Hủy tìm trận ngẫu nhiên"
        private void btnCancelFindGame_Click(object sender, EventArgs e)
        {
            // Gửi lệnh CANCEL_FIND_GAME đến server
            client.Send(new SocketData(SocketCommand.CANCEL_FIND_GAME, "", Point.Empty));

            // Cập nhật UI ngay lập tức (trước khi nhận phản hồi từ server)
            lblTitle.Text = "Online Players"; // Đặt lại tiêu đề
            btnChallenge.Enabled = true;      // Kích hoạt lại nút thách đấu
            btnFindRandom.Enabled = true;     // Kích hoạt lại nút tìm trận ngẫu nhiên

            // ẨN NÚT HỦY TÌM TRẬN
            btnCancelFindGame.Visible = false; // <-- THÊM DÒNG NÀY

            // Tùy chọn: Xóa lựa chọn trong ListBox nếu có
            lstPlayers.ClearSelected();
        }

        /// <summary>
        /// Xử lý sự kiện khi người dùng nhấn nút "Exit".
        /// Thoát hoàn toàn ứng dụng.
        /// </summary>
        /// <param name="sender">Đối tượng gửi sự kiện (Button).</param>
        /// <param name="e">Tham số sự kiện.</param>
        private void btnExit_Click(object sender, EventArgs e)
        {
            Application.Exit(); // Đóng tất cả các form và kết thúc ứng dụng.
        }

        /// <summary>
        /// Xử lý sự kiện khi người dùng nhấn nút "Log Out".
        /// Đăng xuất bằng cách khởi động lại ứng dụng, quay lại màn hình đăng nhập.
        /// </summary>
        /// <param name="sender">Đối tượng gửi sự kiện (Button).</param>
        /// <param name="e">Tham số sự kiện.</param>
        private void btnLogOut_Click(object sender, EventArgs e)
        {
            // Application.Restart() sẽ đóng tất cả các form hiện tại và khởi động lại ứng dụng
            // từ phương thức Main, hiệu quả như một hành động đăng xuất.
            Application.Restart();
        }

        /// <summary>
        /// Xử lý sự kiện khi người dùng nhấn nút "Refresh".
        /// Gửi yêu cầu cập nhật danh sách người chơi đang online từ server.
        /// </summary>
        /// <param name="sender">Đối tượng gửi sự kiện (Button).</param>
        /// <param name="e">Tham số sự kiện.</param>
        private void btnRefresh_Click(object sender, EventArgs e)
        {
            // Gửi yêu cầu lấy danh sách người chơi lên server.
            client.Send(new SocketData(SocketCommand.GET_PLAYER_LIST, "", Point.Empty));
        }

        /// <summary>
        /// Gửi tin nhắn từ ô nhập liệu chat sảnh chờ lên server.
        /// Tin nhắn sẽ được hiển thị ngay lập tức trong khung chat của người gửi với định dạng của mình (căn phải, màu xanh).
        /// </summary>
        private void SendLobbyMessage()
        {
            string message = txtLobbyMessage.Text.Trim(); // Lấy nội dung tin nhắn và loại bỏ khoảng trắng thừa.
            if (!string.IsNullOrEmpty(message))
            {
                // Hiển thị tin nhắn của chính người dùng ngay lập tức trong khung chat của họ.
                // Server sẽ phát sóng tin nhắn này đến những người khác, nhưng không gửi lại cho chính người gửi.
                // Tin nhắn của mình sẽ căn phải và màu xanh
                UpdateLobbyChatDisplay($"{message} :[{this.clientUsername}]", Color.Blue, true, HorizontalAlignment.Right);

                // Gửi tin nhắn đến server để được phát sóng đến các client khác trong sảnh chờ.
                // Nội dung tin nhắn gửi đi vẫn là message thô, server sẽ thêm username.
                this.client.Send(new SocketData(SocketCommand.LOBBY_CHAT_MESSAGE_SENT, message, Point.Empty));
                txtLobbyMessage.Clear(); // Xóa nội dung trong ô nhập liệu.
                txtLobbyMessage.Focus(); // Giữ focus trên ô nhập liệu để người dùng có thể gõ tiếp.
            }
        }

        /// <summary>
        /// Cập nhật hiển thị chat ở sảnh chờ (RichTextBox) một cách an toàn từ bất kỳ luồng nào.
        /// Phương thức này sử dụng Invoke để đảm bảo cập nhật UI trên luồng chính.
        /// Đã thêm tham số `alignment` để kiểm soát căn chỉnh văn bản.
        /// </summary>
        /// <param name="message">Nội dung tin nhắn cần hiển thị.</param>
        /// <param name="color">Màu của văn bản tin nhắn.</param>
        /// <param name="bold">True nếu văn bản nên in đậm, False nếu không.</param>
        /// <param name="alignment">Căn chỉnh của văn bản (Left, Right, Center).</param>
        private void UpdateLobbyChatDisplay(string message, Color color, bool bold, HorizontalAlignment alignment)
        {
            // Kiểm tra xem cuộc gọi có cần Invoke để chuyển sang luồng UI chính hay không.
            if (rtbLobbyChat.InvokeRequired)
            {
                // Nếu đang ở luồng khác, Invoke delegate để thực hiện cập nhật trên luồng UI.
                rtbLobbyChat.Invoke(new UpdateChatDisplayDelegate(UpdateLobbyChatDisplay), message, color, bold, alignment);
            }
            else
            {
                // Nếu đã ở trên luồng UI, cập nhật RichTextBox trực tiếp.
                rtbLobbyChat.SelectionStart = rtbLobbyChat.TextLength; // Đặt con trỏ ở cuối văn bản.
                rtbLobbyChat.SelectionLength = 0; // Đặt độ dài lựa chọn là 0.

                rtbLobbyChat.SelectionColor = color; // Đặt màu cho văn bản mới.
                // Đặt font style (in đậm hoặc thường) cho văn bản mới.
                rtbLobbyChat.SelectionFont = new Font(rtbLobbyChat.Font, bold ? FontStyle.Bold : FontStyle.Regular);
                rtbLobbyChat.SelectionAlignment = alignment; // Đặt căn chỉnh cho văn bản mới.

                rtbLobbyChat.AppendText($"{message}{Environment.NewLine}"); // Thêm tin nhắn và xuống dòng.
                rtbLobbyChat.ScrollToCaret(); // Tự động cuộn xuống cuối để hiển thị tin nhắn mới nhất.

                // Reset màu và căn chỉnh về mặc định cho văn bản tiếp theo (hoặc về Left)
                rtbLobbyChat.SelectionColor = rtbLobbyChat.ForeColor; // Reset về màu chữ mặc định của RichTextBox
                rtbLobbyChat.SelectionFont = new Font(rtbLobbyChat.Font, FontStyle.Regular); // Reset về font thường
                rtbLobbyChat.SelectionAlignment = HorizontalAlignment.Left; // Đặt lại căn chỉnh về trái cho tin nhắn tiếp theo
            }
        }

        /// <summary>
        /// Xử lý sự kiện Click cho nút gửi tin nhắn chat sảnh chờ.
        /// </summary>
        /// <param name="sender">Đối tượng gửi sự kiện (Button).</param>
        /// <param name="e">Tham số sự kiện.</param>
        private void BtnSendLobbyMessage_Click(object sender, EventArgs e)
        {
            SendLobbyMessage(); // Gọi phương thức gửi tin nhắn.
        }

        /// <summary>
        /// Xử lý sự kiện KeyPress cho ô nhập liệu chat sảnh chờ.
        /// Gửi tin nhắn nếu phím Enter được nhấn.
        /// </summary>
        /// <param name="sender">Đối tượng gửi sự kiện (TextBox).</param>
        /// <param name="e">Tham số sự kiện KeyPress.</param>
        private void TxtLobbyMessage_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter) // Kiểm tra nếu phím Enter được nhấn.
            {
                e.Handled = true; // Ngăn chặn ký tự Enter mặc định (và âm thanh "ding").
                SendLobbyMessage(); // Gửi tin nhắn.
            }
        }
    }
}
