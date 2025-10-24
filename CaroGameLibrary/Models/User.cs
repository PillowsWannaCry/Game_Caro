using System; // Cần thiết cho thuộc tính [Serializable]

namespace CaroGameLibrary.Models
{
    /// <summary>
    /// Lớp User đại diện cho mô hình dữ liệu của một người dùng trong hệ thống game Caro.
    /// Nó lưu trữ thông tin cá nhân và thống kê game của người chơi.
    /// </summary>
    [Serializable]
    public class User
    {
        /// <summary>
        /// ID duy nhất của người dùng.
        /// </summary>
        public int UserID { get; set; }

        /// <summary>
        /// Tên đăng nhập của người dùng.
        /// </summary>
        public string Username { get; set; }

        /// <summary>
        /// Tên hiển thị của người dùng trong game.
        /// </summary>
        public string DisplayName { get; set; }

        /// <summary>
        /// Địa chỉ email của người dùng.
        /// </summary>
        public string Email { get; set; }

        /// <summary>
        /// Chuỗi hash của mật khẩu người dùng.
        /// Không lưu mật khẩu gốc vì lý do bảo mật.
        /// </summary>
        public string PasswordHash { get; set; }

        /// <summary>
        /// Tổng số trận đấu mà người dùng đã chơi.
        /// </summary>
        public int GamesPlayed { get; set; }

        /// <summary>
        /// Tổng số trận đấu mà người dùng đã thắng.
        /// </summary>
        public int GamesWon { get; set; }

        /// <summary>
        /// Hàm khởi tạo mặc định cho lớp User.
        /// </summary>
        public User() { }

        /// <summary>
        /// Hàm khởi tạo đầy đủ tham số cho lớp User.
        /// </summary>
        /// <param name="userID">ID duy nhất của người dùng.</param>
        /// <param name="username">Tên đăng nhập của người dùng.</param>
        /// <param name="displayName">Tên hiển thị của người dùng.</param>
        /// <param name="email">Địa chỉ email của người dùng.</param>
        /// <param name="passwordHash">Chuỗi hash của mật khẩu.</param>
        /// <param name="gamesPlayed">Số trận đấu đã chơi (mặc định là 0).</param>
        /// <param name="gamesWon">Số trận đấu đã thắng (mặc định là 0).</param>
        public User(int userID, string username, string displayName, string email, string passwordHash, int gamesPlayed = 0, int gamesWon = 0)
        {
            UserID = userID;
            Username = username;
            DisplayName = displayName;
            Email = email;
            PasswordHash = passwordHash;
            GamesPlayed = gamesPlayed;
            GamesWon = gamesWon;
        }
    }
}
