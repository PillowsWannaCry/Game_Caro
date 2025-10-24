using CaroGameClient.Manager;
using CaroGameLibrary;
using CaroGameLibrary.Constant;
using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CaroGameClient.Forms
{
    /// <summary>
    /// Form chính diễn ra ván game Caro.
    /// Quản lý bàn cờ, lượt đi, thời gian và giao tiếp trong trận với server.
    /// </summary>
    public partial class GameRoomForm : Form
    {
        #region Properties
        /// <summary>
        /// Đối tượng quản lý giao diện bàn cờ.
        /// </summary>
        ChessBoardManager ChessBoard;

        /// <summary>
        /// Đối tượng client để giao tiếp với server.
        /// </summary>
        Client client;

        /// <summary>
        /// Dữ liệu khởi đầu trận đấu nhận từ server, chứa thông tin lượt đi đầu tiên và tên đối thủ.
        /// </summary>
        private SocketData startGameData;

        /// <summary>
        /// Tên người dùng của client hiện tại (người chơi tại máy này).
        /// </summary>
        private string myUsername;

        /// <summary>
        /// Số lượt gợi ý còn lại của người chơi tại máy này (tối đa 3 lượt).
        /// </summary>
        private int myHintsLeft;

        /// <summary>
        /// Delegate để cập nhật RichTextBox hiển thị tin nhắn chat một cách an toàn từ các luồng khác.
        /// Thêm tham số HorizontalAlignment để kiểm soát căn chỉnh.
        /// </summary>
        private delegate void UpdateChatDisplayDelegate(string message, Color color, bool bold, HorizontalAlignment alignment);

        // Thuộc tính để lưu trữ đối tượng MenuForm cha
        private MenuForm parentMenuForm;
        #endregion

        /// <summary>
        /// Hàm khởi tạo của GameRoomForm.
        /// </summary>
        /// <param name="client">Đối tượng client đã kết nối đến server.</param>
        /// <param name="startGameData">Dữ liệu bắt đầu trận đấu nhận từ server (chứa tên đối thủ và thông tin lượt đi).</param>
        /// <param name="myUsername">Tên người dùng của client hiện tại.</param>
        public GameRoomForm(Client client, SocketData startGameData, string myUsername, MenuForm parentMenuForm)
        {
            InitializeComponent(); // Khởi tạo các thành phần giao diện người dùng.
            this.client = client;
            this.startGameData = startGameData;
            this.myUsername = myUsername;
            this.myHintsLeft = 3; // Khởi tạo số lượt gợi ý còn lại là 3.
            this.parentMenuForm = parentMenuForm;

            // Thêm sự kiện KeyPress cho TextBox nhập tin nhắn để gửi tin khi nhấn Enter
            this.txtChatMessage.KeyPress += new KeyPressEventHandler(txtChatMessage_KeyPress);
        }

        /// <summary>
        /// Xử lý sự kiện khi form được tải lên lần đầu.
        /// </summary>
        private void GameRoomForm_Load(object sender, EventArgs e)
        {
            // Thiết lập các thông số cho thanh đếm ngược thời gian (progress bar và timer).
            tmCownDown.Interval = Cons.COOL_DOWN_INTERVAL; // Khoảng thời gian cập nhật của timer.
            progressBar1.Maximum = Cons.COOL_DOWN_TIME;   // Giá trị tối đa của progress bar (tổng thời gian lượt đi).
            progressBar1.Step = Cons.COOL_DOWN_STEP;     // Bước nhảy của progress bar mỗi khi timer tick.
            progressBar1.Value = 0;                      // Khởi tạo giá trị progress bar về 0.

            // Kiểm tra tính hợp lệ của client và dữ liệu bắt đầu game.
            if (this.client == null || this.startGameData == null)
            {
                MessageBox.Show("Connection error or no match information available.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                this.Close(); // Đóng form nếu có lỗi kết nối hoặc thiếu thông tin trận đấu.
                return;
            }

            // Lấy tên đối thủ từ gói tin START_GAME.
            string opponentName = startGameData.Message;
            // Xác định xem có phải lượt của người chơi hiện tại không dựa vào Point.X (1 là lượt của mình, 0 là của đối thủ).
            bool isMyTurn = startGameData.Point.X == 1;

            // Xác định ai là Player 1 (đi X), ai là Player 2 (đi O) để hiển thị đúng tên.
            string player1Name = isMyTurn ? this.myUsername : opponentName;
            string player2Name = isMyTurn ? opponentName : this.myUsername;

            ChessBoard = new ChessBoardManager(pnlChessBoard, txtPlayerName, pctbMark, player1Name, player2Name);
            // Đăng ký sự kiện khi người chơi đánh dấu một ô trên bàn cờ.
            ChessBoard.PlayerMarked += ChessBoard_PlayerMarked;
            ChessBoard.DrawChessBoard(); // Vẽ bàn cờ lần đầu.

            // Bắt đầu game với thông tin lượt đi ban đầu.
            ChessBoard.StartGame(isMyTurn);

            // Thiết lập trạng thái ban đầu của giao diện dựa vào lượt đi.
            pnlChessBoard.Enabled = isMyTurn; // Vô hiệu hóa/kích hoạt bàn cờ.
            if (isMyTurn)
            {
                lblStatus.Text = "Your turn!"; // Hiển thị trạng thái lượt đi của mình.
            }
            else
            {
                lblStatus.Text = "Waiting for opponent's move..."; // Hiển thị trạng thái chờ đối thủ.
            }

            // Luôn khởi động timer khi form được tải.
            // Timer này sẽ đếm ngược cho lượt hiện tại, dù là của mình hay đối thủ.
            tmCownDown.Start();

            Listen(); // Bắt đầu lắng nghe các gói tin từ server trên một luồng riêng để tránh làm treo giao diện.
            UpdateHintUI(); // Cập nhật giao diện nút gợi ý ban đầu.
            btnHint.Enabled = isMyTurn && (myHintsLeft > 0); // Đảm bảo nút gợi ý được cập nhật đúng ngay khi form tải.
        }

        /// <summary>
        /// Kết thúc ván game, dừng bộ đếm thời gian và đóng form.
        /// </summary>
        void EndGame()
        {
            tmCownDown.Stop();
            progressBar1.Value = 0;
            pnlChessBoard.Enabled = false;

            // Các button điều khiển game cũng nên bị vô hiệu hóa
            btnSurrender.Enabled = false;
            btnHint.Enabled = false;
            btnSendChat.Enabled = false;
            txtChatMessage.Enabled = false;

            // Đảm bảo việc đóng form được thực hiện trên luồng UI chính
            if (this.InvokeRequired) // Kiểm tra nếu cần Invoke
            {
                this.Invoke((MethodInvoker)(() =>
                {
                    this.Close(); // Đóng form game.
                }));
            }
            else
            {
                this.Close(); // Nếu đã ở luồng UI, đóng trực tiếp.
            }
        }

        /// <summary>
        /// Xử lý sự kiện khi người chơi tại máy này thực hiện một nước đi.
        /// </summary>
        private void ChessBoard_PlayerMarked(object sender, ButtonClickEvent e)
        {
            tmCownDown.Stop(); // Dừng timer của mình
            progressBar1.Value = 0; // Reset progress bar
            pnlChessBoard.Enabled = false; // Vô hiệu hóa bàn cờ của mình

            this.Invoke((MethodInvoker)(() => {
                lblStatus.Text = "Waiting for opponent's move..."; // Cập nhật trạng thái chờ đối thủ
            }));

            if (client != null)
            {
                try
                {
                    Task.Run(() =>
                    {
                        client.Send(new SocketData(SocketCommand.SEND_POINT, "", e.ClickedPoint));
                    });
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error sending move: {ex.Message}");
                    this.Close();
                }
            }
            // Sau khi gửi nước đi, khởi động lại timer để nó đếm ngược cho lượt của đối thủ trên màn hình của mình
            tmCownDown.Start();
        }

        /// <summary>
        /// Xử lý sự kiện Tick của bộ đếm thời gian (tmCownDown).
        /// Mỗi lần timer tick, progress bar sẽ được cập nhật.
        /// </summary>
        private void tmCownDown_Tick(object sender, EventArgs e)
        {
            progressBar1.PerformStep(); // Tăng giá trị của progress bar theo bước đã định nghĩa.

            if (progressBar1.Value >= progressBar1.Maximum) // Nếu thời gian đã hết.
            {
                // 1. Dừng bộ đếm thời gian.
                tmCownDown.Stop();

                // 2. Vô hiệu hóa bàn cờ để người chơi không thể đi thêm nước nào nữa.
                pnlChessBoard.Enabled = false;

                // 3. Gửi thông báo hết giờ lên cho server.
                client.Send(new SocketData(SocketCommand.TIME_OUT, "I ran out of time.", Point.Empty));

                // Client sẽ không tự đóng form nữa, mà sẽ chờ server gửi lệnh END_GAME về để xử lý kết thúc game.
            }
        }

        /// <summary>
        /// Tạo và bắt đầu một luồng riêng để liên tục lắng nghe dữ liệu từ server.
        /// </summary>
        private void Listen()
        {
            Thread listenThread = new Thread(() =>
            {
                while (true) // Vòng lặp vô hạn để lắng nghe.
                {
                    try
                    {
                        SocketData data = client.Receive(); // Nhận gói dữ liệu từ server.

                        if (data != null)
                        {
                            // Nếu nhận được dữ liệu, xử lý nó.
                            ProcessData(data);
                        }
                        else
                        {
                            // Nếu data là null, có nghĩa là kết nối đã bị đóng từ phía server hoặc có lỗi.
                            break; // Thoát khỏi vòng lặp lắng nghe.
                        }
                    }
                    catch (Exception ex)
                    {
                        // Khi có lỗi (ví dụ: mất kết nối đột ngột với server), kết thúc game.
                        EndGame();
                        break; // Thoát khỏi vòng lặp lắng nghe.
                    }
                }
            });
            listenThread.IsBackground = true; // Đảm bảo luồng này sẽ tự tắt khi ứng dụng chính thoát.
            listenThread.Start();             // Bắt đầu luồng lắng nghe.
        }

        /// <summary>
        /// Xử lý gói tin nhận được từ server.
        /// Đã sửa đổi để phân biệt màu tin nhắn chat, loại bỏ dòng trống thừa và căn chỉnh tin nhắn.
        /// </summary>
        private void ProcessData(SocketData data)
        {
            // Sử dụng Invoke để đảm bảo các thao tác trên UI được thực hiện trên luồng chính (UI thread),
            // tránh lỗi cross-thread.
            this.Invoke((MethodInvoker)(() =>
            {
                switch (data.Command)
                {
                    case SocketCommand.SEND_POINT:
                        lblStatus.Text = "Your turn!";
                        pnlChessBoard.Enabled = true;
                        ChessBoard.OtherPlayerMark(data.Point);

                        progressBar1.Value = 0; // Reset progress bar cho lượt của mình
                        tmCownDown.Start(); // Khởi động timer cho lượt của mình

                        btnHint.Enabled = true && (myHintsLeft > 0);
                        break;
                    case SocketCommand.SEND_MESSAGE:
                        // Nhận tin nhắn chat từ server.
                        // Server định dạng: "[Username]: Message"
                        string fullMessage = data.Message;
                        string senderName = "";
                        string chatContent = fullMessage;

                        // Tách tên người gửi và nội dung tin nhắn
                        int firstColonIndex = fullMessage.IndexOf(':');
                        if (firstColonIndex != -1)
                        {
                            senderName = fullMessage.Substring(0, firstColonIndex).Trim(); // Ví dụ: "[Username]"
                            chatContent = fullMessage.Substring(firstColonIndex + 1).Trim(); // Ví dụ: "Message"
                        }

                        // Kiểm tra xem tin nhắn có phải của chính mình không (dựa trên tên người gửi)
                        // myUsername không có dấu ngoặc vuông, senderName có
                        bool isMyMessage = senderName.Replace("[", "").Replace("]", "") == myUsername;

                        // Nếu tin nhắn là của chính mình, bỏ qua xử lý vì đã hiển thị cục bộ
                        if (isMyMessage)
                        {
                            return;
                        }

                        // Cập nhật hiển thị chat với màu và căn chỉnh phù hợp.
                        // Tin nhắn của đối thủ: [opponentUsername]: message (căn trái, màu đen, không in đậm)
                        // Đảm bảo senderName luôn có dấu ngoặc vuông (server đã gửi có)
                        UpdateGameChatDisplay($"{senderName}: {chatContent}", Color.Black, false, HorizontalAlignment.Left);
                        break;
                    case SocketCommand.SEND_HINT:
                        Point hintPoint = data.Point;
                        HighlightHint(hintPoint);

                        myHintsLeft--;
                        UpdateHintUI();
                        break;

                    case SocketCommand.NOTIFY:
                        MessageBox.Show(data.Message, "Notification");
                        if (data.Message.Contains("out of suggestions") || data.Message.Contains("No valid hint found at this time."))
                        {
                            btnHint.Enabled = pnlChessBoard.Enabled && (myHintsLeft > 0);
                        }
                        else if (!btnHint.Enabled && myHintsLeft > 0 && pnlChessBoard.Enabled)
                        {
                            btnHint.Enabled = true;
                        }
                        UpdateHintUI();
                        break;
                    case SocketCommand.END_GAME:
                    case SocketCommand.OPPONENT_QUIT:
                    case SocketCommand.QUIT:
                        MessageBox.Show(data.Message, "Game Over");
                        EndGame(); // Gọi EndGame() để dừng timer
                        btnHint.Enabled = false;
                        break;
                    default:
                        break;
                }
            }));
        }

        /// <summary>
        /// Xử lý sự kiện khi người dùng nhấn nút "Đầu hàng".
        /// </summary>
        private void btnSurrender_Click(object sender, EventArgs e)
        {
            var result = MessageBox.Show("Are you sure you want to surrender?", "Confirm Surrender",
                                         MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                client.Send(new SocketData(SocketCommand.SURRENDER, "", Point.Empty));
            }
        }

        /// <summary>
        /// Xử lý sự kiện khi người dùng nhấn nút "Thoát".
        /// </summary>
        private void btnExit_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        /// <summary>
        /// Gửi tin nhắn từ ô nhập liệu chat trong game lên server.
        /// Tin nhắn sẽ được hiển thị ngay lập tức trong khung chat của người gửi với định dạng của mình (căn phải, màu xanh).
        /// </summary>
        private void btnSendChat_Click(object sender, EventArgs e)
        {
            string message = txtChatMessage.Text.Trim();
            if (!string.IsNullOrEmpty(message))
            {
                // Hiển thị tin nhắn của chính người dùng ngay lập tức với định dạng: message :[myUsername]
                UpdateGameChatDisplay($"{message} :[{myUsername}]", Color.Blue, true, HorizontalAlignment.Right);

                // Gửi raw message đến server, server sẽ thêm username và dấu ngoặc vuông
                client.Send(new SocketData(SocketCommand.SEND_MESSAGE, message, Point.Empty));

                txtChatMessage.Clear();
                txtChatMessage.Focus();
            }
        }

        /// <summary>
        /// Xử lý sự kiện KeyPress trên TextBox nhập tin nhắn.
        /// Gửi tin nhắn nếu phím Enter được nhấn.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void txtChatMessage_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Kiểm tra xem phím Enter có được nhấn hay không (mã ASCII 13)
            if (e.KeyChar == (char)Keys.Enter)
            {
                btnSendChat_Click(sender, e); // Gọi phương thức xử lý sự kiện click của nút Gửi
                e.Handled = true; // Ngăn không cho phím Enter tạo ra dòng mới trong TextBox
            }
        }

        /// <summary>
        /// Cập nhật trạng thái hiển thị của nút và label gợi ý.
        /// </summary>
        private void UpdateHintUI()
        {
            if (btnHint != null)
            {
                btnHint.Enabled = (myHintsLeft > 0) && pnlChessBoard.Enabled;
            }
            if (lblHintsLeft != null)
            {
                lblHintsLeft.Text = $"Hints left: {myHintsLeft}/3";
            }
        }

        /// <summary>
        /// Xử lý sự kiện khi người dùng nhấn nút "Gợi ý".
        /// </summary>
        private void btnHint_Click(object sender, EventArgs e)
        {
            if (!pnlChessBoard.Enabled)
            {
                MessageBox.Show("You can only request a hint during your turn.", "Not Your Turn", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (myHintsLeft <= 0)
            {
                MessageBox.Show("You have no hints left!", "Out of Hints", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            btnHint.Enabled = false;
            client.Send(new SocketData(SocketCommand.REQUEST_HINT, "", Point.Empty));
        }

        /// <summary>
        /// Làm nổi bật ô gợi ý trên bàn cờ trong một khoảng thời gian ngắn.
        /// </summary>
        /// <param name="point">Tọa độ ô cần làm nổi bật.</param>
        private void HighlightHint(Point point)
        {
            if (point != Point.Empty && point.X >= 0 && point.Y >= 0 &&
                point.Y < Cons.CHESS_BOARD_HEIGHT && point.X < Cons.CHESS_BOARD_WIDTH)
            {
                Button hintButton = ChessBoard.Matrix[point.Y][point.X];
                Color originalBackColor = hintButton.BackColor;
                hintButton.BackColor = Color.Yellow;

                System.Windows.Forms.Timer hintTimer = new System.Windows.Forms.Timer();
                hintTimer.Interval = 5000;
                hintTimer.Tag = hintButton;
                hintTimer.Tick += (s, ev) =>
                {
                    Button btn = (Button)((System.Windows.Forms.Timer)s).Tag;
                    btn.BackColor = originalBackColor;
                    ((System.Windows.Forms.Timer)s).Stop();
                    ((System.Windows.Forms.Timer)s).Dispose();
                };
                hintTimer.Start();
            }
        }

        /// <summary>
        /// Cập nhật hiển thị chat trong game (RichTextBox) một cách an toàn từ bất kỳ luồng nào.
        /// Phương thức này sử dụng Invoke để đảm bảo cập nhật UI trên luồng chính.
        /// Đã thêm tham số `alignment` để kiểm soát căn chỉnh văn bản.
        /// </summary>
        /// <param name="message">Nội dung tin nhắn cần hiển thị.</param>
        /// <param name="color">Màu của văn bản tin nhắn.</param>
        /// <param name="bold">True nếu văn bản nên in đậm, False nếu không.</param>
        /// <param name="alignment">Căn chỉnh của văn bản (Left, Right, Center).</param>
        private void UpdateGameChatDisplay(string message, Color color, bool bold, HorizontalAlignment alignment)
        {
            if (rtbChatHistory.InvokeRequired)
            {
                rtbChatHistory.Invoke(new UpdateChatDisplayDelegate(UpdateGameChatDisplay), message, color, bold, alignment);
            }
            else
            {
                rtbChatHistory.SelectionStart = rtbChatHistory.TextLength;
                rtbChatHistory.SelectionLength = 0;

                rtbChatHistory.SelectionColor = color;
                rtbChatHistory.SelectionFont = new Font(rtbChatHistory.Font, bold ? FontStyle.Bold : FontStyle.Regular);
                rtbChatHistory.SelectionAlignment = alignment;

                rtbChatHistory.AppendText($"{message}{Environment.NewLine}");
                rtbChatHistory.ScrollToCaret();

                // Reset màu và căn chỉnh về mặc định (hoặc căn trái) cho các tin nhắn tiếp theo
                rtbChatHistory.SelectionColor = rtbChatHistory.ForeColor;
                rtbChatHistory.SelectionFont = new Font(rtbChatHistory.Font, FontStyle.Regular);
                rtbChatHistory.SelectionAlignment = HorizontalAlignment.Left;
            }
        }

        private void GameRoomForm_FormClosing(object sender, FormClosingEventArgs e)
        {

        }
    }
}
