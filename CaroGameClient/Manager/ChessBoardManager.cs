using CaroGameLibrary.Models; 
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms; 

namespace CaroGameClient.Manager
{
    /// <summary>
    /// Lớp quản lý logic và giao diện cho bàn cờ Caro.
    /// Chịu trách nhiệm vẽ bàn cờ, xử lý lượt đi của người chơi, và cập nhật giao diện.
    /// </summary>
    public class ChessBoardManager
    {
        #region Properties

        /// <summary>
        /// Panel chứa các ô cờ (các đối tượng Button).
        /// </summary>
        private Panel chessBoard;
        public Panel ChessBoard { get => chessBoard; set => chessBoard = value; }

        /// <summary>
        /// Danh sách chứa thông tin của hai người chơi (Player 1 và Player 2).
        /// Player 1 thường là 'X', Player 2 là 'O'.
        /// </summary>
        private List<Player> players;
        public List<Player> Players { get => players; set => players = value; }

        /// <summary>
        /// Chỉ số của người chơi hiện tại (0 là Player 1, 1 là Player 2).
        /// </summary>
        private int currentPlayerIndex;
        public int CurrentPlayerIndex { get => currentPlayerIndex; set => currentPlayerIndex = value; }

        /// <summary>
        /// TextBox dùng để hiển thị tên của người chơi đang có lượt đi.
        /// </summary>
        private TextBox playerName;
        public TextBox PlayerName { get => playerName; set => playerName = value; }

        /// <summary>
        /// PictureBox dùng để hiển thị hình ảnh quân cờ (X hoặc O) của người chơi hiện tại.
        /// </summary>
        private PictureBox playerMark;
        public PictureBox PlayerMark { get => playerMark; set => playerMark = value; }

        /// <summary>
        /// Ma trận hai chiều (List of List of Button) lưu trữ các đối tượng Button, đại diện cho bàn cờ.
        /// Mỗi Button là một ô cờ trên bàn.
        /// </summary>
        private List<List<Button>> matrix;
        public List<List<Button>> Matrix { get => matrix; set => matrix = value; }

        /// <summary>
        /// Sự kiện được kích hoạt khi người chơi tại máy này thực hiện một nước đi.
        /// Sự kiện này sẽ truyền tọa độ của ô cờ vừa được đánh dấu.
        /// </summary>
        private event EventHandler<ButtonClickEvent> playerMarked;
        public event EventHandler<ButtonClickEvent> PlayerMarked
        {
            add { playerMarked += value; }
            remove { playerMarked -= value; }
        }

        /// <summary>
        /// Sự kiện được kích hoạt khi trò chơi kết thúc.
        /// </summary>
        private event EventHandler endedGame;
        public event EventHandler EndedGame
        {
            add { endedGame += value; }
            remove { endedGame -= value; }
        }
        #endregion

        #region Initialize
        /// <summary>
        /// Khởi tạo một đối tượng ChessBoardManager mới.
        /// </summary>
        /// <param name="chessBoard">Panel để vẽ và chứa các ô cờ.</param>
        /// <param name="playerName">Textbox dùng để hiển thị tên người chơi có lượt đi.</param>
        /// <param name="mark">PictureBox dùng để hiển thị quân cờ của người chơi hiện tại (X hoặc O).</param>
        /// <param name="player1Name">Tên của người chơi 1 (thường là 'X').</param>
        /// <param name="player2Name">Tên của người chơi 2 (thường là 'O').</param>
        public ChessBoardManager(Panel chessBoard, TextBox playerName, PictureBox mark, string player1Name, string player2Name)
        {
            this.ChessBoard = chessBoard; // Gán Panel chứa bàn cờ.
            this.PlayerName = playerName; // Gán TextBox hiển thị tên người chơi.
            this.PlayerMark = mark;       // Gán PictureBox hiển thị quân cờ.

            // Khởi tạo danh sách người chơi với tên và hình ảnh quân cờ tương ứng.
            // Sử dụng tên được truyền vào thay vì tên mặc định.
            this.Players = new List<Player>()
            {
                new Player(player1Name, Properties.Resources.X), // Người chơi 1 với quân X.
                new Player(player2Name, Properties.Resources.O)  // Người chơi 2 với quân O.
            };
        }
        #endregion

        #region Methods

        /// <summary>
        /// Thiết lập trạng thái ban đầu khi bắt đầu một ván game mới.
        /// </summary>
        /// <param name="isMyTurnFirst">Xác định xem người chơi tại máy này có đi trước hay không.
        /// Lưu ý: Lớp này chỉ đặt lượt chơi ban đầu là Player 1 (chỉ số 0), việc xử lý
        /// lượt đi của người chơi tại máy này hay đối thủ sẽ được quyết định ở GameRoomForm
        /// thông qua Enable/Disable Panel ChessBoard.</param>
        public void StartGame(bool isMyTurnFirst)
        {
            this.CurrentPlayerIndex = 0; // Mặc định bắt đầu với người chơi 1 (đi quân X).
            UpdatePlayerInfoUI();        // Cập nhật thông tin người chơi lên giao diện.
        }

        /// <summary>
        /// Vẽ bàn cờ bằng cách tự động tạo ra một lưới các đối tượng Button.
        /// Mỗi Button đại diện cho một ô cờ trên bàn.
        /// </summary>
        public void DrawChessBoard()
        {
            chessBoard.Enabled = true; // Đảm bảo bàn cờ được kích hoạt.
            ChessBoard.Controls.Clear(); // Xóa các ô cờ cũ nếu có (ví dụ khi vẽ lại).
            Matrix = new List<List<Button>>(); // Khởi tạo lại ma trận chứa các Button.

            Button oldButton = new Button() { Width = 0, Location = new Point(0, 0) }; // Button ảo để tính toán vị trí.

            // Duyệt qua từng hàng và cột để tạo các ô cờ.
            for (int i = 0; i < CaroGameLibrary.Constant.Cons.CHESS_BOARD_HEIGHT; i++)
            {
                Matrix.Add(new List<Button>()); // Thêm một hàng mới vào ma trận.
                for (int j = 0; j < CaroGameLibrary.Constant.Cons.CHESS_BOARD_WIDTH; j++)
                {
                    Button btn = new Button()
                    {
                        Width = CaroGameLibrary.Constant.Cons.CHESS_WIDTH,  // Chiều rộng của ô cờ.
                        Height = CaroGameLibrary.Constant.Cons.CHESS_HEIGHT, // Chiều cao của ô cờ.
                        // Tính toán vị trí của ô cờ dựa trên vị trí của ô liền trước.
                        Location = new Point(oldButton.Location.X + oldButton.Width, oldButton.Location.Y),
                        BackgroundImageLayout = ImageLayout.Stretch, // Đảm bảo hình ảnh quân cờ co giãn vừa ô.
                        Tag = i.ToString() // Lưu chỉ số hàng vào Tag để dễ dàng lấy lại tọa độ khi click.
                    };

                    btn.Click += btn_Click; // Đăng ký sự kiện Click cho mỗi ô cờ.
                    ChessBoard.Controls.Add(btn); // Thêm Button vào Panel chứa bàn cờ.
                    Matrix[i].Add(btn);           // Thêm Button vào ma trận quản lý.
                    oldButton = btn;              // Cập nhật oldButton cho ô tiếp theo.
                }
                // Sau khi vẽ xong một hàng, đặt lại vị trí X của oldButton về 0 và tăng Y để bắt đầu hàng mới.
                oldButton.Location = new Point(0, oldButton.Location.Y + CaroGameLibrary.Constant.Cons.CHESS_HEIGHT);
                oldButton.Width = 0; // Reset chiều rộng để đảm bảo vị trí X của ô đầu tiên hàng mới là 0.
                oldButton.Height = 0; // Reset chiều cao.
            }
        }

        /// <summary>
        /// Cập nhật giao diện (tên và hình ảnh quân cờ) để phản ánh lượt đi của người chơi hiện tại.
        /// </summary>
        private void UpdatePlayerInfoUI()
        {
            Player currentPlayer = Players[this.CurrentPlayerIndex]; // Lấy thông tin người chơi hiện tại.
            this.PlayerName.Text = currentPlayer.Name;              // Hiển thị tên người chơi.
            this.PlayerMark.Image = currentPlayer.Mark;             // Hiển thị hình ảnh quân cờ của người chơi.
        }

        /// <summary>
        /// Xử lý sự kiện click cho mỗi ô trên bàn cờ do người chơi tại máy này thực hiện.
        /// </summary>
        void btn_Click(object sender, EventArgs e)
        {
            Button btn = sender as Button; // Lấy đối tượng Button đã được click.
            if (btn.BackgroundImage != null) return; // Nếu ô đã được đánh dấu (có quân cờ), không làm gì cả.

            // Đặt hình ảnh quân cờ của người chơi hiện tại lên ô.
            btn.BackgroundImage = Players[this.CurrentPlayerIndex].Mark;

            // Kích hoạt sự kiện `playerMarked` để thông báo cho GameRoomForm về nước đi này.
            // Truyền tọa độ của ô vừa được đánh dấu.
            playerMarked?.Invoke(this, new ButtonClickEvent(GetChessPoint(btn)));

            // Chuyển sang lượt người chơi tiếp theo.
            this.CurrentPlayerIndex = 1 - this.CurrentPlayerIndex; // Đảo chỉ số người chơi (0 -> 1, 1 -> 0).
            UpdatePlayerInfoUI(); // Cập nhật thông tin người chơi trên giao diện.
        }

        /// <summary>
        /// Đánh dấu một nước đi của đối thủ lên bàn cờ.
        /// Phương thức này được gọi khi nhận được nước đi từ server.
        /// </summary>
        /// <param name="point">Tọa độ nước đi của đối thủ.</param>
        public void OtherPlayerMark(Point point)
        {
            Button btn = Matrix[point.Y][point.X]; // Lấy đối tượng Button tại tọa độ đối thủ đã đi.
            if (btn.BackgroundImage != null) return; // Nếu ô đã được đánh dấu, không làm gì cả (phòng trường hợp trùng lặp).

            // Đặt hình ảnh quân cờ của đối thủ lên ô.
            btn.BackgroundImage = Players[this.CurrentPlayerIndex].Mark;

            // Chuyển lượt lại cho người chơi hiện tại (mình).
            this.CurrentPlayerIndex = 1 - this.CurrentPlayerIndex; // Đảo chỉ số người chơi.
            UpdatePlayerInfoUI(); // Cập nhật thông tin người chơi trên giao diện.
        }

        /// <summary>
        /// Kích hoạt sự kiện kết thúc game.
        /// </summary>
        public void EndGame()
        {
            endedGame?.Invoke(this, new EventArgs()); // Gọi sự kiện `endedGame`.
        }

        /// <summary>
        /// Lấy tọa độ (dòng, cột) của một ô cờ từ đối tượng Button.
        /// </summary>
        /// <param name="btn">Nút bấm trên bàn cờ (đối tượng Button).</param>
        /// <returns>Tọa độ Point (X=cột, Y=hàng) của nút bấm.</returns>
        private Point GetChessPoint(Button btn)
        {
            int vertical = Convert.ToInt32(btn.Tag); // Lấy chỉ số hàng từ thuộc tính Tag của Button.
            int horizontal = Matrix[vertical].IndexOf(btn); // Tìm chỉ số cột (horizontal) của Button trong hàng.
            return new Point(horizontal, vertical); // Trả về tọa độ Point.
        }
        #endregion
    }

    /// <summary>
    /// Lớp chứa dữ liệu cho sự kiện click chuột lên một ô cờ.
    /// Kế thừa từ EventArgs để có thể sử dụng làm tham số cho các sự kiện.
    /// </summary>
    public class ButtonClickEvent : EventArgs
    {
        /// <summary>
        /// Tọa độ của ô đã được click.
        /// </summary>
        public Point ClickedPoint { get; set; }

        /// <summary>
        /// Hàm khởi tạo của ButtonClickEvent.
        /// </summary>
        /// <param name="point">Tọa độ (Point) của ô cờ đã được click.</param>
        public ButtonClickEvent(Point point)
        {
            this.ClickedPoint = point; // Gán tọa độ đã click.
        }
    }
}
