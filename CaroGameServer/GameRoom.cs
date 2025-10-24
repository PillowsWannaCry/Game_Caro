using CaroGameLibrary;
using System;
using System.Drawing;
using System.Linq;

namespace CaroGameServer
{
    /// <summary>
    /// Quản lý logic trò chơi Caro cho một phòng game giữa hai người chơi.
    /// Lớp này chịu trách nhiệm xử lý các nước đi, kiểm tra điều kiện thắng,
    /// và giao tiếp trạng thái game đến các client.
    /// </summary>
    public class GameRoom
    {
        // Các đối tượng người chơi
        /// <summary>
        /// Người chơi 1 (đi quân X).
        /// </summary>
        private ClientHandler player1;

        /// <summary>
        /// Người chơi 2 (đi quân O).
        /// </summary>
        private ClientHandler player2;

        // Các biến trạng thái game
        /// <summary>
        /// Chỉ số của người chơi hiện tại có lượt đi (0 là player1, 1 là player2).
        /// </summary>
        private int currentPlayerIndex;

        /// <summary>
        /// Bàn cờ ảo để lưu trạng thái game trên server.
        /// 0 = ô trống, 1 = quân của player1, 2 = quân của player2.
        /// </summary>
        private int[,] boardState;

        // Các biến quản lý gợi ý
        /// <summary>
        /// Số lượt gợi ý đã sử dụng bởi Người chơi 1.
        /// </summary>
        private int hintsUsedPlayer1;

        /// <summary>
        /// Số lượt gợi ý đã sử dụng bởi Người chơi 2.
        /// </summary>
        private int hintsUsedPlayer2;

        // Các thuộc tính công khai để lấy tên người dùng của người chơi
        /// <summary>
        /// Thuộc tính chỉ đọc để lấy tên người dùng của Người chơi 1.
        /// </summary>
        public string Player1Username => player1?.Username;

        /// <summary>
        /// Thuộc tính chỉ đọc để lấy tên người dùng của Người chơi 2.
        /// </summary>
        public string Player2Username => player2?.Username;

        /// <summary>
        /// Hàm khởi tạo một phòng game mới.
        /// </summary>
        /// <param name="p1">Client handler của Người chơi 1.</param>
        /// <param name="p2">Client handler của Người chơi 2.</param>

        /// <summary>
        /// Tham chiếu đến Server chính.
        /// </summary>
        private Server mainServer; 
        public GameRoom(ClientHandler p1, ClientHandler p2, Server serverInstance)
        {
            this.player1 = p1;
            this.player2 = p2;
            this.mainServer = serverInstance;
            this.currentPlayerIndex = 0; // Người chơi 1 luôn đi trước.

            this.hintsUsedPlayer1 = 0; // Khởi tạo số lượt gợi ý cho Người chơi 1.
            this.hintsUsedPlayer2 = 0; // Khởi tạo số lượt gợi ý cho Người chơi 2.

            // Khởi tạo bàn cờ ảo dựa trên kích thước được định nghĩa trong thư viện CaroGameLibrary.Constant.Cons.
            this.boardState = new int[CaroGameLibrary.Constant.Cons.CHESS_BOARD_HEIGHT, CaroGameLibrary.Constant.Cons.CHESS_BOARD_WIDTH];

            // Gửi lệnh bắt đầu game đến cả hai người chơi.
            // Gửi cho player1 lệnh START_GAME, kèm theo tên của player2 và Point(1, 0) để xác định lượt đi.
            player1.Send(new SocketData(SocketCommand.START_GAME, player2.Username, new Point(1, 0)));
            // Gửi cho player2 lệnh START_GAME, kèm theo tên của player1 và Point(0, 0) để xác định lượt đi.
            player2.Send(new SocketData(SocketCommand.START_GAME, player1.Username, new Point(0, 0)));
        }

        // Các phương thức nội bộ để lấy client handler của người chơi (chỉ dùng trong GameRoom)
        /// <summary>
        /// Lấy ClientHandler của Người chơi 1. Dùng nội bộ trong GameRoom.
        /// (Không nên công khai ra ngoài để đảm bảo tính đóng gói).
        /// </summary>
        internal ClientHandler GetPlayer1Handler() { return player1; }

        /// <summary>
        /// Lấy ClientHandler của Người chơi 2. Dùng nội bộ trong GameRoom.
        /// </summary>
        internal ClientHandler GetPlayer2Handler() { return player2; }

        /// <summary>
        /// Kiểm tra xem một client có phải là người chơi trong phòng này không.
        /// </summary>
        /// <param name="player">Client cần kiểm tra.</param>
        /// <returns>True nếu client là người chơi của phòng, ngược lại là False.</returns>
        public bool HasPlayer(ClientHandler player)
        {
            return player == player1 || player == player2;
        }

        /// <summary>
        /// Lấy đối thủ của một người chơi trong phòng.
        /// </summary>
        /// <param name="player">Người chơi hiện tại.</param>
        /// <returns>ClientHandler của đối thủ, hoặc null nếu không tìm thấy.</returns>
        public ClientHandler GetOpponent(ClientHandler player)
        {
            if (player == player1) return player2;
            if (player == player2) return player1;
            return null;
        }

        /// <summary>
        /// Xử lý một nước đi nhận được từ client.
        /// </summary>
        /// <param name="point">Tọa độ của nước đi.</param>
        /// <param name="sender">Client đã thực hiện nước đi.</param>
        public void ProcessMove(Point point, ClientHandler sender)
        {
            // Kiểm tra xem có đúng lượt của người gửi không.
            if ((currentPlayerIndex == 0 && sender != player1) || (currentPlayerIndex == 1 && sender != player2))
            {
                return; // Bỏ qua nếu đi sai lượt.
            }

            // Xác thực nước đi (đảm bảo ô chưa được đánh và nằm trong biên).
            // Mặc dù client đã kiểm tra, server vẫn nên kiểm tra lại để đảm bảo tính toàn vẹn dữ liệu.
            if (point.X < 0 || point.X >= CaroGameLibrary.Constant.Cons.CHESS_BOARD_WIDTH ||
                point.Y < 0 || point.Y >= CaroGameLibrary.Constant.Cons.CHESS_BOARD_HEIGHT ||
                boardState[point.Y, point.X] != 0)
            {
                // Tùy chọn: Gửi lại thông báo lỗi cho người gửi nếu cần.
                sender.Send(new SocketData(SocketCommand.NOTIFY, "Invalid move: square is already occupied or out of bounds.", Point.Empty));
                return;
            }

            // Cập nhật bàn cờ ảo với nước đi mới.
            boardState[point.Y, point.X] = currentPlayerIndex + 1; // 1 cho Người chơi 1 (X), 2 cho Người chơi 2 (O).

            // Khởi tạo AIManager để kiểm tra trạng thái game.
            AIManager aiChecker = new AIManager(boardState);

            // Kiểm tra xem nước đi này có gây ra chiến thắng không.
            if (aiChecker.IsEndGame(point, currentPlayerIndex + 1)) // Sử dụng hàm từ AIManager để kiểm tra.
            {
                HandleWin(sender);
            }
            // Nếu không thắng, kiểm tra xem bàn cờ đã đầy (hòa) chưa.
            else if (IsBoardFull())
            {
                HandleDraw();
            }
            // Nếu không thắng, không hòa, chuyển lượt và gửi nước đi cho đối thủ.
            else
            {
                // Chuyển lượt.
                currentPlayerIndex = 1 - currentPlayerIndex;

                // Gửi nước đi cho người chơi còn lại.
                ClientHandler targetPlayer = (sender == player1) ? player2 : player1;
                targetPlayer.Send(new SocketData(SocketCommand.SEND_POINT, "", point));
            }
        }

        /// <summary>
        /// Xử lý yêu cầu gợi ý nước đi từ một người chơi.
        /// </summary>
        /// <param name="sender">Client yêu cầu gợi ý.</param>
        public void ProcessHintRequest(ClientHandler sender)
        {
            int maxHints = 3; // Số lượt gợi ý tối đa cho mỗi người chơi.

            int currentHintsUsed;
            int playerValue; // Giá trị quân cờ của người gửi (1 hoặc 2).

            // Xác định người chơi gửi yêu cầu và số lượt gợi ý của họ.
            if (sender == player1)
            {
                currentHintsUsed = hintsUsedPlayer1;
                playerValue = 1;
            }
            else if (sender == player2)
            {
                currentHintsUsed = hintsUsedPlayer2;
                playerValue = 2;
            }
            else
            {
                // Người gửi không phải là người chơi trong phòng này.
                sender.Send(new SocketData(SocketCommand.NOTIFY, "You are not a player in this room.", Point.Empty));
                return;
            }

            // Kiểm tra xem người chơi đã hết lượt gợi ý chưa.
            if (currentHintsUsed >= maxHints)
            {
                sender.Send(new SocketData(SocketCommand.NOTIFY, "You have used all your hints (maximum 3 times).", Point.Empty));
                return;
            }

            // Tạo đối tượng AIManager với trạng thái bàn cờ hiện tại.
            AIManager ai = new AIManager(boardState);
            Point hintPoint = ai.FindBestMove(playerValue); // Gọi AI để tìm nước đi tốt nhất.

            if (hintPoint != Point.Empty) // Nếu tìm thấy nước đi gợi ý.
            {
                // Tăng số lượt gợi ý đã sử dụng SAU KHI tìm thấy gợi ý thành công.
                if (sender == player1)
                {
                    hintsUsedPlayer1++;
                }
                else
                {
                    hintsUsedPlayer2++;
                }
                sender.Send(new SocketData(SocketCommand.SEND_HINT, $"Hint: move at ({hintPoint.X}, {hintPoint.Y}). You have {maxHints - currentHintsUsed - 1} hints left.", hintPoint));
            }
            else
            {
                // Trường hợp không tìm thấy nước đi hợp lệ (ví dụ: bàn cờ đầy).
                sender.Send(new SocketData(SocketCommand.NOTIFY, "No valid hint found at this time.", Point.Empty));
            }
        }

        /// <summary>
        /// Xử lý logic khi có người chiến thắng.
        /// </summary>
        /// <param name="winner">Client của người chiến thắng.</param>
        private void HandleWin(ClientHandler winner)
        {
            // Xác định người thua cuộc.
            ClientHandler loser = (winner == player1) ? player2 : player1;
            // Gửi thông báo chiến thắng cho người thắng.
            winner.Send(new SocketData(SocketCommand.END_GAME, "Congratulations! You have won!", Point.Empty));
            // Gửi thông báo thua cuộc cho người thua.
            loser.Send(new SocketData(SocketCommand.END_GAME, "You have lost.", Point.Empty));
            // Cập nhật thống kê người chơi
            if (mainServer != null) // Kiểm tra để an toàn
            {
                mainServer.db.UpdateUserGameStats(winner.Username, true);  // Người thắng
                mainServer.db.UpdateUserGameStats(loser.Username, false); // Người thua
                mainServer.NotifyGameEnd(this, winner.Username, loser.Username); // Gửi thông tin về Server
            }
        }

        /// <summary>
        /// Xử lý khi có một người chơi hết giờ.
        /// </summary>
        /// <param name="timedOutPlayer">Client của người chơi đã hết giờ.</param>
        public void HandleTimeout(ClientHandler timedOutPlayer)
        {
            // Xác định người chiến thắng là đối thủ của người hết giờ.
            ClientHandler winner = (timedOutPlayer == player1) ? player2 : player1;
            // Gửi thông báo chiến thắng cho người thắng.
            winner.Send(new SocketData(SocketCommand.END_GAME, $"Your opponent ran out of time.\nYou have won!", Point.Empty));
            // Gửi thông báo thua cho người hết giờ.
            timedOutPlayer.Send(new SocketData(SocketCommand.END_GAME, "You ran out of time and lost.", Point.Empty));
            // Cập nhật thống kê người chơi
            if (mainServer != null)
            {
                mainServer.db.UpdateUserGameStats(winner.Username, true);         // Người thắng
                mainServer.db.UpdateUserGameStats(timedOutPlayer.Username, false); // Người hết giờ thua
                mainServer.NotifyGameEnd(this, winner.Username, timedOutPlayer.Username); // Gửi thông tin về Server
            }
        }

        /// <summary>
        /// Xử lý khi có một người chơi đầu hàng.
        /// </summary>
        /// <param name="surrenderer">Client của người chơi đã đầu hàng.</param>
        public void HandleSurrender(ClientHandler surrenderer)
        {
            // Xác định người chiến thắng là đối thủ của người đầu hàng.
            ClientHandler winner = (surrenderer == player1) ? player2 : player1;
            // Gửi thông báo chiến thắng cho người thắng.
            winner.Send(new SocketData(SocketCommand.END_GAME, $"Your opponent has surrendered.\nYou have won!", Point.Empty));
            // Gửi thông báo đầu hàng cho người đầu hàng.
            surrenderer.Send(new SocketData(SocketCommand.END_GAME, "You have surrendered.", Point.Empty));
            // Cập nhật thống kê người chơi
            if (mainServer != null)
            {
                mainServer.db.UpdateUserGameStats(winner.Username, true);       // Người thắng
                mainServer.db.UpdateUserGameStats(surrenderer.Username, false); // Người đầu hàng thua
                mainServer.NotifyGameEnd(this, winner.Username, surrenderer.Username); // Gửi thông tin về Server
            }
        }

        /// <summary>
        /// Xử lý logic khi trận đấu kết thúc với kết quả hòa.
        /// </summary>
        private void HandleDraw()
        {
            string drawMessage = "The game is a draw! The board is full.";
            // Gửi thông báo hòa cho cả hai người chơi.
            player1.Send(new SocketData(SocketCommand.END_GAME, drawMessage, Point.Empty));
            player2.Send(new SocketData(SocketCommand.END_GAME, drawMessage, Point.Empty));
            // Cập nhật thống kê người chơi (cả hai đều tăng GamesPlayed nhưng không tăng GamesWon)
            if (mainServer != null)
            {
                mainServer.db.UpdateUserGameStats(player1.Username, false); // Hòa, không thắng
                mainServer.db.UpdateUserGameStats(player2.Username, false); // Hòa, không thắng
                mainServer.NotifyGameEnd(this, null, null); // Gửi thông tin về Server, không có người thắng/thua cụ thể
            }
        }

        /// <summary>
        /// Kiểm tra xem toàn bộ bàn cờ đã được điền đầy hay chưa.
        /// </summary>
        /// <returns>True nếu bàn cờ đầy (hòa), ngược lại là False.</returns>
        private bool IsBoardFull()
        {
            for (int y = 0; y < CaroGameLibrary.Constant.Cons.CHESS_BOARD_HEIGHT; y++)
            {
                for (int x = 0; x < CaroGameLibrary.Constant.Cons.CHESS_BOARD_WIDTH; x++)
                {
                    if (boardState[y, x] == 0) // Nếu còn bất kỳ ô trống nào.
                    {
                        return false;
                    }
                }
            }
            return true; // Tất cả các ô đã được điền.
        }

        /// <summary>
        /// Xử lý tin nhắn chat nhận được từ một người chơi trong phòng.
        /// </summary>
        /// <param name="sender">Client đã gửi tin nhắn.</param>
        /// <param name="message">Nội dung tin nhắn.</param>
        public void ProcessChatMessage(ClientHandler sender, string message)
        {
            // Định dạng tin nhắn để hiển thị tên người gửi trong lịch sử chat.
            string formattedMessage = $"[{sender.Username}]: {message}";

            // Gửi tin nhắn đã định dạng cho cả hai người chơi trong phòng.
            // Điều này đảm bảo rằng cả người gửi và người nhận đều thấy tin nhắn trong lịch sử chat của họ.
            player1.Send(new SocketData(SocketCommand.SEND_MESSAGE, formattedMessage, Point.Empty));
            player2.Send(new SocketData(SocketCommand.SEND_MESSAGE, formattedMessage, Point.Empty));
        }

        /// <summary>
        /// Thông báo cho người chơi còn lại khi đối thủ của họ đã thoát.
        /// </summary>
        /// <param name="departedPlayer">Client của người chơi đã thoát.</param>
        public void NotifyPlayerLeft(ClientHandler departedPlayer)
        {
            // Xác định người chơi còn lại.
            ClientHandler remainingPlayer = (departedPlayer == player1) ? player2 : player1;
            // Gửi thông báo đối thủ đã rời trận.
            remainingPlayer.Send(new SocketData(SocketCommand.OPPONENT_QUIT, "Your opponent has left the match.", System.Drawing.Point.Empty));
        }
    }
}