using System;
using System.Drawing;
using CaroGameLibrary.Constant; // Đảm bảo thư viện hằng số được sử dụng

namespace CaroGameServer
{
    /// <summary>
    /// Lớp quản lý logic trí tuệ nhân tạo (AI) để gợi ý nước đi trong game Caro.
    /// AI sẽ đánh giá các nước đi tiềm năng trên bàn cờ để tìm ra nước đi tốt nhất.
    /// </summary>
    public class AIManager
    {
        private readonly int[,] boardState; // Trạng thái bàn cờ hiện tại mà AI đang đánh giá.
        private readonly int boardWidth;    // Chiều rộng của bàn cờ.
        private readonly int boardHeight;   // Chiều cao của bàn cờ.

        // Các hằng số điểm số dùng để đánh giá độ "tốt" của một nước đi.
        private const int WIN_SCORE = 100000;          // Điểm cực cao cho nước đi thắng ngay lập tức.
        private const int BLOCK_WIN_SCORE = 90000;     // Điểm cao cho nước đi ngăn chặn đối thủ thắng ngay.
        private const int FOUR_IN_ROW_OPEN_SCORE = 5000;    // Điểm cho 4 quân liên tiếp hở cả hai đầu (tạo thế tấn công mạnh).
        private const int FOUR_IN_ROW_BLOCKED_SCORE = 1000; // Điểm cho 4 quân liên tiếp bị chặn một đầu.
        private const int THREE_IN_ROW_OPEN_SCORE = 500;    // Điểm cho 3 quân liên tiếp hở cả hai đầu.
        private const int THREE_IN_ROW_BLOCKED_SCORE = 100; // Điểm cho 3 quân liên tiếp bị chặn một đầu.
        private const int TWO_IN_ROW_OPEN_SCORE = 50;     // Điểm cho 2 quân liên tiếp hở cả hai đầu.
        private const int TWO_IN_ROW_BLOCKED_SCORE = 10;    // Điểm cho 2 quân liên tiếp bị chặn một đầu.
        private const int CENTER_PREFERENCE = 5;       // Điểm ưu tiên nhỏ cho các ô gần trung tâm bàn cờ.

        /// <summary>
        /// Khởi tạo một đối tượng AIManager.
        /// </summary>
        /// <param name="currentBoardState">Ma trận 2 chiều biểu diễn trạng thái hiện tại của bàn cờ.</param>
        public AIManager(int[,] currentBoardState)
        {
            this.boardState = currentBoardState; // Gán trạng thái bàn cờ.
            this.boardWidth = Cons.CHESS_BOARD_WIDTH; // Lấy chiều rộng từ hằng số.
            this.boardHeight = Cons.CHESS_BOARD_HEIGHT; // Lấy chiều cao từ hằng số.
        }

        /// <summary>
        /// Tìm một nước đi gợi ý tốt nhất cho người chơi hiện tại bằng cách đánh giá tất cả các ô trống khả thi.
        /// Phương pháp này ưu tiên nước đi thắng trực tiếp, sau đó là nước đi chặn đối thủ thắng,
        /// và cuối cùng là các nước đi tạo chuỗi tấn công/phòng thủ có điểm cao.
        /// </summary>
        /// <param name="playerValue">Giá trị quân cờ của người chơi hiện tại (1 cho X, 2 cho O).</param>
        /// <returns>Tọa độ (Point) của nước đi gợi ý. Trả về Point.Empty nếu không tìm thấy nước đi khả thi nào (ví dụ: bàn cờ đầy).</returns>
        public Point FindBestMove(int playerValue)
        {
            int opponentValue = (playerValue == 1) ? 2 : 1; // Giá trị quân cờ của đối thủ.
            int bestScore = -1; // Điểm tốt nhất tìm được cho đến nay.
            Point bestMove = Point.Empty; // Nước đi tốt nhất tương ứng.

            // Duyệt qua tất cả các ô trên bàn cờ.
            for (int y = 0; y < boardHeight; y++)
            {
                for (int x = 0; x < boardWidth; x++)
                {
                    // Chỉ xem xét các ô trống để thực hiện nước đi.
                    if (boardState[y, x] == 0)
                    {
                        // Bước 1: Kiểm tra xem nước đi này có thắng ngay lập tức cho người chơi hiện tại không.
                        boardState[y, x] = playerValue; // Tạm thời đặt quân của người chơi.
                        if (IsEndGame(new Point(x, y), playerValue))
                        {
                            boardState[y, x] = 0; // Hoàn tác nước đi.
                            return new Point(x, y); // Trả về ngay nước đi thắng.
                        }
                        boardState[y, x] = 0; // Hoàn tác nước đi.

                        // Bước 2: Kiểm tra xem nước đi này có chặn được đối thủ thắng ngay không.
                        boardState[y, x] = opponentValue; // Tạm thời đặt quân của đối thủ.
                        if (IsEndGame(new Point(x, y), opponentValue))
                        {
                            boardState[y, x] = 0; // Hoàn tác nước đi.
                            return new Point(x, y); // Trả về ngay nước đi chặn thắng.
                        }
                        boardState[y, x] = 0; // Hoàn tác nước đi.

                        // Bước 3: Nếu không có nước đi thắng hoặc chặn thắng ngay lập tức, đánh giá điểm số.

                        // Đánh giá điểm tấn công (nếu người chơi hiện tại đặt quân ở đây).
                        boardState[y, x] = playerValue;
                        int attackScore = EvaluateLineScores(new Point(x, y), playerValue, opponentValue);
                        boardState[y, x] = 0; // Hoàn tác nước đi.

                        // Đánh giá điểm phòng thủ (nếu đối thủ đặt quân ở đây, họ sẽ tạo được chuỗi như thế nào).
                        boardState[y, x] = opponentValue;
                        int defenseScore = EvaluateLineScores(new Point(x, y), opponentValue, playerValue);
                        boardState[y, x] = 0; // Hoàn tác nước đi.

                        // Tổng hợp điểm tấn công và phòng thủ.
                        // Có thể điều chỉnh trọng số giữa attackScore và defenseScore tùy theo chiến lược AI mong muốn.
                        int totalScore = attackScore + defenseScore;

                        // Thêm ưu tiên cho các ô gần trung tâm bàn cờ.
                        // Các ô trung tâm thường có nhiều khả năng tạo ra các chuỗi đa hướng.
                        int centerX = boardWidth / 2;
                        int centerY = boardHeight / 2;
                        totalScore += (int)(CENTER_PREFERENCE / (1.0 + Math.Sqrt(Math.Pow(x - centerX, 2) + Math.Pow(y - centerY, 2))));

                        // Cập nhật nước đi tốt nhất nếu tìm thấy điểm số cao hơn.
                        if (totalScore > bestScore)
                        {
                            bestScore = totalScore;
                            bestMove = new Point(x, y);
                        }
                    }
                }
            }

            // Fallback: Nếu không tìm thấy nước đi nào có điểm số (trường hợp bàn cờ gần đầy, hoặc AI không tính toán được nước đi tối ưu),
            // hoặc nếu bàn cờ đã đầy hoàn toàn, trả về Point.Empty.
            if (bestMove == Point.Empty)
            {
                // Nếu chưa tìm thấy nước đi nào và bàn cờ chưa đầy, tìm ô trống đầu tiên như một lựa chọn an toàn.
                for (int y = 0; y < boardHeight; y++)
                {
                    for (int x = 0; x < boardWidth; x++)
                    {
                        if (boardState[y, x] == 0)
                        {
                            return new Point(x, y); // Trả về ô trống đầu tiên tìm thấy.
                        }
                    }
                }
            }

            return bestMove; // Trả về nước đi tốt nhất đã tìm được.
        }

        /// <summary>
        /// Đánh giá điểm số của các chuỗi quân cờ tiềm năng (2, 3, 4 quân) xung quanh một điểm cụ thể,
        /// theo 4 hướng chính (ngang, dọc, chéo chính, chéo phụ).
        /// Phương thức này không kiểm tra điều kiện thắng trực tiếp, chỉ tập trung vào việc tạo chuỗi.
        /// </summary>
        /// <param name="point">Vị trí của nước đi giả định cần đánh giá.</param>
        /// <param name="currentPlayer">Giá trị quân cờ của người chơi đang được đánh giá (1 hoặc 2).</param>
        /// <param name="opponentPlayer">Giá trị quân cờ của đối thủ.</param>
        /// <returns>Tổng điểm số của các chuỗi tìm thấy.</returns>
        private int EvaluateLineScores(Point point, int currentPlayer, int opponentPlayer)
        {
            int totalScore = 0;
            // Định nghĩa các hướng cần kiểm tra: ngang, dọc, chéo chính, chéo phụ.
            Point[] directions = new Point[]
            {
                new Point(1, 0),      // Ngang (x+, y)
                new Point(0, 1),      // Dọc (x, y+)
                new Point(1, 1),      // Chéo chính (x+, y+)
                new Point(1, -1)      // Chéo phụ (x+, y-)
            };

            // Duyệt qua từng hướng và cộng điểm.
            foreach (var dir in directions)
            {
                totalScore += GetLineScoreInDirection(point, dir.X, dir.Y, currentPlayer, opponentPlayer);
            }
            return totalScore;
        }

        /// <summary>
        /// Tính điểm của một chuỗi quân cờ theo một hướng cụ thể (gồm cả hai chiều từ điểm đặt quân).
        /// </summary>
        /// <param name="point">Vị trí trung tâm (nơi đặt quân).</param>
        /// <param name="dx">Thay đổi theo trục X (hướng).</param>
        /// <param name="dy">Thay đổi theo trục Y (hướng).</param>
        /// <param name="evaluatePlayerValue">Giá trị quân cờ của người chơi đang được đánh giá.</param>
        /// <param name="otherPlayerValue">Giá trị quân cờ của đối thủ.</param>
        /// <returns>Điểm số của chuỗi tìm thấy trong hướng này.</returns>
        private int GetLineScoreInDirection(Point point, int dx, int dy, int evaluatePlayerValue, int otherPlayerValue)
        {
            int count = 1; // Bắt đầu với quân cờ tại điểm hiện tại (nơi giả định đặt quân).
            int blockedEnds = 0; // Số đầu bị chặn (bởi biên bàn cờ hoặc quân đối thủ).

            // Kiểm tra theo chiều dương (ví dụ: sang phải, xuống dưới, chéo phải-dưới).
            for (int i = 1; i <= 4; i++) // Kiểm tra 4 ô tiếp theo trong cùng một chuỗi 5.
            {
                int nx = point.X + i * dx;
                int ny = point.Y + i * dy;

                if (nx >= 0 && nx < boardWidth && ny >= 0 && ny < boardHeight) // Nếu ô nằm trong biên bàn cờ.
                {
                    if (boardState[ny, nx] == evaluatePlayerValue) // Nếu là quân của người chơi đang đánh giá.
                    {
                        count++; // Tăng số quân trong chuỗi.
                    }
                    else if (boardState[ny, nx] == otherPlayerValue) // Nếu là quân của đối thủ.
                    {
                        blockedEnds++; // Chuỗi bị chặn một đầu bởi quân đối thủ.
                        break; // Dừng kiểm tra theo hướng này.
                    }
                    else // Nếu là ô trống.
                    {
                        break; // Chuỗi kết thúc tại ô trống này.
                    }
                }
                else // Nếu ô nằm ngoài biên bàn cờ.
                {
                    blockedEnds++; // Chuỗi bị chặn một đầu bởi biên.
                    break; // Dừng kiểm tra theo hướng này.
                }
            }

            // Kiểm tra theo chiều âm (ngược lại: sang trái, lên trên, chéo trái-trên).
            for (int i = 1; i <= 4; i++) // Kiểm tra 4 ô trước đó.
            {
                int nx = point.X - i * dx;
                int ny = point.Y - i * dy;

                if (nx >= 0 && nx < boardWidth && ny >= 0 && ny < boardHeight) // Nếu ô nằm trong biên bàn cờ.
                {
                    if (boardState[ny, nx] == evaluatePlayerValue) // Nếu là quân của người chơi đang đánh giá.
                    {
                        count++; // Tăng số quân trong chuỗi.
                    }
                    else if (boardState[ny, nx] == otherPlayerValue) // Nếu là quân của đối thủ.
                    {
                        blockedEnds++; // Chuỗi bị chặn một đầu bởi quân đối thủ.
                        break; // Dừng kiểm tra theo hướng này.
                    }
                    else // Nếu là ô trống.
                    {
                        break; // Chuỗi kết thúc tại ô trống này.
                    }
                }
                else // Nếu ô nằm ngoài biên bàn cờ.
                {
                    blockedEnds++; // Chuỗi bị chặn một đầu bởi biên.
                    break; // Dừng kiểm tra theo hướng này.
                }
            }

            // Cộng điểm dựa trên độ dài chuỗi và số đầu bị chặn.
            int lineScore = 0;
            switch (count)
            {
                case 4:
                    if (blockedEnds == 0) lineScore += FOUR_IN_ROW_OPEN_SCORE; // 4 quân hở 2 đầu: rất mạnh.
                    else if (blockedEnds == 1) lineScore += FOUR_IN_ROW_BLOCKED_SCORE; // 4 quân bị chặn 1 đầu: vẫn tốt.
                    break;
                case 3:
                    if (blockedEnds == 0) lineScore += THREE_IN_ROW_OPEN_SCORE; // 3 quân hở 2 đầu: tạo thế tấn công.
                    else if (blockedEnds == 1) lineScore += THREE_IN_ROW_BLOCKED_SCORE; // 3 quân bị chặn 1 đầu.
                    break;
                case 2:
                    if (blockedEnds == 0) lineScore += TWO_IN_ROW_OPEN_SCORE; // 2 quân hở 2 đầu.
                    else if (blockedEnds == 1) lineScore += TWO_IN_ROW_BLOCKED_SCORE; // 2 quân bị chặn 1 đầu.
                    break;
            }
            return lineScore;
        }

        /// <summary>
        /// Kiểm tra xem nước đi này có gây ra chiến thắng cho người chơi cụ thể hay chưa.
        /// Một người chơi thắng khi có 5 quân liên tiếp trên một hàng ngang, dọc hoặc chéo.
        /// </summary>
        /// <param name="point">Tọa độ của nước đi cuối cùng được thực hiện.</param>
        /// <param name="playerValue">Giá trị quân cờ của người chơi cần kiểm tra (1 hoặc 2).</param>
        /// <returns>True nếu người chơi thắng sau nước đi này, ngược lại là false.</returns>
        public bool IsEndGame(Point point, int playerValue)
        {
            // Kiểm tra thắng theo 4 hướng: ngang, dọc, chéo chính và chéo phụ.
            return IsEndHorizontal(point, playerValue) ||
                   IsEndVertical(point, playerValue) ||
                   IsEndPrimaryDiagonal(point, playerValue) ||
                   IsEndSubDiagonal(point, playerValue);
        }

        /// <summary>
        /// Kiểm tra điều kiện thắng theo hàng ngang.
        /// </summary>
        /// <param name="point">Tọa độ của nước đi cuối cùng.</param>
        /// <param name="playerValue">Giá trị quân cờ của người chơi.</param>
        /// <returns>True nếu có 5 quân liên tiếp theo hàng ngang, ngược lại là false.</returns>
        private bool IsEndHorizontal(Point point, int playerValue)
        {
            int count = 0;
            // Xác định phạm vi kiểm tra: 4 ô về bên trái và 4 ô về bên phải từ điểm hiện tại.
            int startCol = Math.Max(0, point.X - 4);
            int endCol = Math.Min(boardWidth - 1, point.X + 4);

            for (int i = startCol; i <= endCol; i++)
            {
                if (boardState[point.Y, i] == playerValue)
                {
                    count++;
                }
                else
                {
                    count = 0; // Reset số lượng nếu gặp quân đối thủ hoặc ô trống.
                }
                if (count >= 5) return true; // Đã tìm thấy 5 quân liên tiếp.
            }
            return false;
        }

        /// <summary>
        /// Kiểm tra điều kiện thắng theo hàng dọc.
        /// </summary>
        /// <param name="point">Tọa độ của nước đi cuối cùng.</param>
        /// <param name="playerValue">Giá trị quân cờ của người chơi.</param>
        /// <returns>True nếu có 5 quân liên tiếp theo hàng dọc, ngược lại là false.</returns>
        private bool IsEndVertical(Point point, int playerValue)
        {
            int count = 0;
            // Xác định phạm vi kiểm tra: 4 ô về phía trên và 4 ô về phía dưới từ điểm hiện tại.
            int startRow = Math.Max(0, point.Y - 4);
            int endRow = Math.Min(boardHeight - 1, point.Y + 4);

            for (int i = startRow; i <= endRow; i++)
            {
                if (boardState[i, point.X] == playerValue)
                {
                    count++;
                }
                else
                {
                    count = 0; // Reset số lượng nếu gặp quân đối thủ hoặc ô trống.
                }
                if (count >= 5) return true; // Đã tìm thấy 5 quân liên tiếp.
            }
            return false;
        }

        /// <summary>
        /// Kiểm tra điều kiện thắng theo đường chéo chính (từ trên trái xuống dưới phải).
        /// </summary>
        /// <param name="point">Tọa độ của nước đi cuối cùng.</param>
        /// <param name="playerValue">Giá trị quân cờ của người chơi.</param>
        /// <returns>True nếu có 5 quân liên tiếp theo đường chéo chính, ngược lại là false.</returns>
        private bool IsEndPrimaryDiagonal(Point point, int playerValue)
        {
            int count = 0;
            // Tìm điểm bắt đầu xa nhất về phía trên trái của chuỗi 5 quân.
            // Di chuyển ngược lại đường chéo cho đến khi chạm biên hoặc di chuyển đủ 4 ô.
            int startX = point.X;
            int startY = point.Y;
            for (int i = 0; i < 4; i++)
            {
                if (startX > 0 && startY > 0)
                {
                    startX--;
                    startY--;
                }
                else
                {
                    break;
                }
            }

            // Di chuyển dọc theo đường chéo, kiểm tra 5 ô liên tiếp.
            for (int i = 0; (startX + i < boardWidth && startY + i < boardHeight) && i < 9; i++) // Kiểm tra tối đa 9 ô xung quanh điểm (4 trái, 1 điểm, 4 phải)
            {
                if (boardState[startY + i, startX + i] == playerValue)
                {
                    count++;
                }
                else
                {
                    count = 0; // Reset số lượng.
                }
                if (count >= 5) return true; // Đã tìm thấy 5 quân liên tiếp.
            }
            return false;
        }

        /// <summary>
        /// Kiểm tra điều kiện thắng theo đường chéo phụ (từ dưới trái lên trên phải).
        /// </summary>
        /// <param name="point">Tọa độ của nước đi cuối cùng.</param>
        /// <param name="playerValue">Giá trị quân cờ của người chơi.</param>
        /// <returns>True nếu có 5 quân liên tiếp theo đường chéo phụ, ngược lại là false.</returns>
        private bool IsEndSubDiagonal(Point point, int playerValue)
        {
            int count = 0;
            // Tìm điểm bắt đầu xa nhất về phía dưới trái của chuỗi 5 quân.
            // Di chuyển ngược lại đường chéo phụ cho đến khi chạm biên hoặc di chuyển đủ 4 ô.
            int startX = point.X;
            int startY = point.Y;
            for (int i = 0; i < 4; i++)
            {
                if (startX > 0 && startY < boardHeight - 1)
                {
                    startX--;
                    startY++;
                }
                else
                {
                    break;
                }
            }

            // Di chuyển dọc theo đường chéo phụ, kiểm tra 5 ô liên tiếp.
            for (int i = 0; (startX + i < boardWidth && startY - i >= 0) && i < 9; i++) // Kiểm tra tối đa 9 ô xung quanh điểm
            {
                if (boardState[startY - i, startX + i] == playerValue)
                {
                    count++;
                }
                else
                {
                    count = 0; // Reset số lượng.
                }
                if (count >= 5) return true; // Đã tìm thấy 5 quân liên tiếp.
            }
            return false;
        }
    }
}
