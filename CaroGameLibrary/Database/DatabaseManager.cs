using System;
using System.Collections.Generic; // Cần thiết cho List<User>
using System.Configuration; // Cần thiết cho ConfigurationManager để đọc chuỗi kết nối
using System.Data.SqlClient; // Cần thiết cho tương tác với SQL Server
using System.Security.Cryptography; // Cần thiết cho SHA256
using System.Text; // Cần thiết cho Encoding, StringBuilder
using CaroGameLibrary.Models; // Cần thiết để sử dụng lớp User

namespace CaroGameLibrary.Database
{
    /// <summary>
    /// Lớp tiện ích tĩnh này chứa các hàm phụ trợ dùng chung cho toàn bộ ứng dụng.
    /// </summary>
    public static class Utils
    {
        /// <summary>
        /// Băm một chuỗi đầu vào (thường là mật khẩu) bằng thuật toán SHA256.
        /// Quá trình băm giúp bảo mật mật khẩu bằng cách lưu trữ một chuỗi băm thay vì mật khẩu gốc.
        /// </summary>
        /// <param name="input">Chuỗi cần băm.</param>
        /// <returns>Chuỗi đã được băm dưới dạng hexa (hexadecimal).</returns>
        public static string ComputeHash(string input)
        {
            // Sử dụng khối 'using' để đảm bảo đối tượng SHA256 được giải phóng đúng cách
            // sau khi hoàn tất việc băm.
            using (SHA256 sha256 = SHA256.Create())
            {
                // Bước 1: Chuyển chuỗi đầu vào thành một mảng byte bằng cách sử dụng UTF8 encoding.
                // Điều này đảm bảo rằng các ký tự đặc biệt được xử lý đúng cách.
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(input));

                // Bước 2: Dùng StringBuilder để xây dựng chuỗi kết quả một cách hiệu quả.
                // StringBuilder tối ưu hơn việc nối chuỗi liên tục bằng toán tử '+'
                // khi xử lý nhiều lần nối chuỗi.
                StringBuilder builder = new StringBuilder();
                foreach (byte b in bytes)
                {
                    // Bước 3: Chuyển mỗi byte trong mảng băm thành dạng chuỗi hexa 2 ký tự.
                    // "x2" định dạng byte thành hai chữ số thập lục phân (hexadecimal).
                    builder.Append(b.ToString("x2"));
                }
                return builder.ToString(); // Trả về chuỗi băm hoàn chỉnh.
            }
        }
    }

    /// <summary>
    /// Lớp DatabaseManager quản lý tất cả các tương tác với cơ sở dữ liệu của game Caro.
    /// Nó cung cấp các phương thức để đăng ký, đăng nhập, thêm, cập nhật, xóa và tìm kiếm người dùng.
    /// </summary>
    public class DatabaseManager
    {
        /// <summary>
        /// Chuỗi kết nối đến cơ sở dữ liệu. Chuỗi này được lấy từ tệp cấu hình
        /// (ví dụ: App.config cho ứng dụng desktop hoặc Web.config cho ứng dụng web)
        /// để dễ dàng cấu hình và bảo mật thông tin kết nối.
        /// </summary>
        private readonly string connectionString;

        /// <summary>
        /// Hàm khởi tạo của DatabaseManager.
        /// Lấy chuỗi kết nối từ ConfigurationManager.
        /// </summary>
        public DatabaseManager()
        {
            // Đảm bảo "DB_CaroGame" tồn tại trong mục <connectionStrings> của file cấu hình.
            connectionString = ConfigurationManager.ConnectionStrings["DB_CaroGame"].ConnectionString;
        }

        /// <summary>
        /// Đăng ký một người dùng mới vào cơ sở dữ liệu.
        /// Phương thức này kiểm tra xem tên người dùng đã tồn tại chưa trước khi thêm.
        /// </summary>
        /// <param name="username">Tên đăng nhập mới.</param>
        /// <param name="displayName">Tên hiển thị của người dùng.</param>
        /// <param name="email">Địa chỉ email của người dùng.</param>
        /// <param name="passwordHash">Mật khẩu đã được băm.</param>
        /// <returns>True nếu đăng ký thành công (thêm người dùng mới), ngược lại là False (nếu tên người dùng đã tồn tại hoặc có lỗi).</returns>
        public bool RegisterUser(string username, string displayName, string email, string passwordHash)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                try
                {
                    conn.Open(); // Mở kết nối đến cơ sở dữ liệu.

                    // Bước 1: Kiểm tra xem tên người dùng đã tồn tại chưa.
                    string checkQuery = "SELECT COUNT(*) FROM Users WHERE Username = @username";
                    using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@username", username);
                        int existingUsers = (int)checkCmd.ExecuteScalar();
                        if (existingUsers > 0)
                        {
                            // Tên người dùng đã tồn tại, không thể đăng ký.
                            return false;
                        }
                    }

                    // Bước 2: Chèn người dùng mới vào cơ sở dữ liệu.
                    // Sử dụng tham số (@user, @pass,...) giúp ngăn chặn lỗi bảo mật SQL Injection.
                    string insertQuery = "INSERT INTO Users (Username, PasswordHash, GamesPlayed, GamesWon, DisplayName, Email) VALUES (@username, @passwordHash, @gamesPlayed, @gamesWon, @displayName, @email)";
                    using (SqlCommand insertCmd = new SqlCommand(insertQuery, conn))
                    {
                        insertCmd.Parameters.AddWithValue("@username", username);
                        insertCmd.Parameters.AddWithValue("@passwordHash", passwordHash);
                        insertCmd.Parameters.AddWithValue("@gamesPlayed", 0); // Mặc định số trận đã chơi là 0.
                        insertCmd.Parameters.AddWithValue("@gamesWon", 0);    // Mặc định số trận thắng là 0.
                        insertCmd.Parameters.AddWithValue("@displayName", displayName);
                        insertCmd.Parameters.AddWithValue("@email", email);

                        // ExecuteNonQuery() trả về số dòng bị ảnh hưởng. Nếu > 0 nghĩa là đã chèn thành công.
                        return insertCmd.ExecuteNonQuery() > 0;
                    }
                }
                catch (Exception ex)
                {
                    // Ghi log lỗi vào console hoặc một hệ thống log khác để gỡ lỗi.
                    Console.WriteLine($"Error during user registration: {ex.Message}");
                    return false; // Đăng ký thất bại do lỗi hệ thống.
                }
            }
        }

        /// <summary>
        /// Xác thực thông tin đăng nhập của người dùng với cơ sở dữ liệu.
        /// </summary>
        /// <param name="username">Tên đăng nhập do người dùng cung cấp.</param>
        /// <param name="passwordHash">Mật khẩu đã được băm do người dùng cung cấp.</param>
        /// <returns>True nếu thông tin đăng nhập chính xác, ngược lại là False.</returns>
        public bool Login(string username, string passwordHash)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                try
                {
                    conn.Open(); // Mở kết nối đến cơ sở dữ liệu.

                    // Câu lệnh SQL để đếm số lượng người dùng có Username và PasswordHash khớp.
                    string query = "SELECT COUNT(*) FROM Users WHERE Username = @user AND PasswordHash = @pass";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@user", username);
                        cmd.Parameters.AddWithValue("@pass", passwordHash);

                        // ExecuteScalar() trả về giá trị của cột đầu tiên trong dòng kết quả đầu tiên.
                        // Trong trường hợp này là số lượng các dòng khớp.
                        int result = (int)cmd.ExecuteScalar();

                        // Nếu kết quả > 0, nghĩa là tìm thấy một người dùng hợp lệ với thông tin đã cho.
                        return result > 0;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error during user login: {ex.Message}");
                    return false; // Đăng nhập thất bại do lỗi hệ thống.
                }
            }
        }

        /// <summary>
        /// Lấy tất cả người dùng từ cơ sở dữ liệu.
        /// </summary>
        /// <returns>Danh sách các đối tượng User chứa thông tin của tất cả người dùng.</returns>
        public List<User> GetAllUsers()
        {
            List<User> users = new List<User>();
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                try
                {
                    conn.Open(); // Mở kết nối đến cơ sở dữ liệu.

                    // Chọn tất cả các cột cần thiết từ bảng Users.
                    string query = "SELECT UserID, Username, PasswordHash, GamesPlayed, GamesWon, DisplayName, Email FROM Users";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            // Duyệt qua từng dòng dữ liệu đọc được.
                            while (reader.Read())
                            {
                                // Đọc dữ liệu từ SqlDataReader và tạo đối tượng User.
                                // Sử dụng GetOrdinal để lấy chỉ số cột theo tên, tránh lỗi nếu thứ tự cột thay đổi.
                                users.Add(new User(
                                    reader.GetInt32(reader.GetOrdinal("UserID")),
                                    reader.GetString(reader.GetOrdinal("Username")),
                                    reader.GetString(reader.GetOrdinal("DisplayName")),
                                    reader.GetString(reader.GetOrdinal("Email")),
                                    reader.GetString(reader.GetOrdinal("PasswordHash")),
                                    reader.IsDBNull(reader.GetOrdinal("GamesPlayed")) ? 0 : reader.GetInt32(reader.GetOrdinal("GamesPlayed")), // Xử lý trường NULL
                                    reader.IsDBNull(reader.GetOrdinal("GamesWon")) ? 0 : reader.GetInt32(reader.GetOrdinal("GamesWon"))       // Xử lý trường NULL
                                ));
                            }
                        } // reader.Close() được gọi tự động khi khối using kết thúc.
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error retrieving all users: {ex.Message}");
                    // Có thể ném lại ngoại lệ hoặc trả về danh sách rỗng tùy theo yêu cầu xử lý lỗi.
                }
            }
            return users; // Trả về danh sách người dùng đã đọc được.
        }

        /// <summary>
        /// Tìm kiếm người dùng trong cơ sở dữ liệu theo Username hoặc DisplayName.
        /// Tìm kiếm sẽ khớp một phần chuỗi (LIKE '%searchTerm%').
        /// </summary>
        /// <param name="searchTerm">Từ khóa tìm kiếm.</param>
        /// <returns>Danh sách các đối tượng User khớp với từ khóa tìm kiếm.</returns>
        public List<User> SearchUsers(string searchTerm)
        {
            List<User> users = new List<User>();
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                try
                {
                    conn.Open(); // Mở kết nối đến cơ sở dữ liệu.

                    string query = "SELECT UserID, Username, PasswordHash, GamesPlayed, GamesWon, DisplayName, Email FROM Users WHERE Username LIKE @searchTerm OR DisplayName LIKE @searchTerm";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        // Thêm ký tự '%' để tìm kiếm các chuỗi chứa searchTerm.
                        cmd.Parameters.AddWithValue("@searchTerm", "%" + searchTerm + "%");
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                users.Add(new User(
                                    reader.GetInt32(reader.GetOrdinal("UserID")),
                                    reader.GetString(reader.GetOrdinal("Username")),
                                    reader.GetString(reader.GetOrdinal("DisplayName")),
                                    reader.GetString(reader.GetOrdinal("Email")),
                                    reader.GetString(reader.GetOrdinal("PasswordHash")),
                                    reader.IsDBNull(reader.GetOrdinal("GamesPlayed")) ? 0 : reader.GetInt32(reader.GetOrdinal("GamesPlayed")),
                                    reader.IsDBNull(reader.GetOrdinal("GamesWon")) ? 0 : reader.GetInt32(reader.GetOrdinal("GamesWon"))
                                ));
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error searching users: {ex.Message}");
                }
            }
            return users;
        }

        /// <summary>
        /// Thêm một người dùng mới vào cơ sở dữ liệu (thường dùng cho chức năng quản lý, không phải đăng ký).
        /// Phương thức này không kiểm tra tên người dùng trùng lặp vì chức năng `RegisterUser` đã làm điều đó.
        /// </summary>
        /// <param name="user">Đối tượng User chứa thông tin người dùng cần thêm.</param>
        /// <returns>True nếu thêm thành công, ngược lại là False.</returns>
        public bool AddUser(User user)
        {
            // Trong bối cảnh này, phương thức RegisterUser đã xử lý việc kiểm tra trùng lặp và thêm user.
            // Phương thức AddUser này có thể được dùng cho các thao tác quản trị viên mà không cần kiểm tra trùng lặp lại,
            // hoặc đơn giản là một cách khác để thêm user mà không qua luồng đăng ký chuẩn.
            // Để đảm bảo tính nhất quán, bạn có thể gọi RegisterUser ở đây hoặc đảm bảo
            // logic kiểm tra trùng lặp được xử lý ở lớp cao hơn (ví dụ: ServerForm).

            // Nếu muốn thêm kiểm tra trùng lặp ở đây để phương thức này độc lập hơn:
            // if (IsUsernameTaken(user.Username)) return false;

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                try
                {
                    conn.Open();
                    string insertQuery = "INSERT INTO Users (Username, PasswordHash, GamesPlayed, GamesWon, DisplayName, Email) VALUES (@username, @passwordHash, @gamesPlayed, @gamesWon, @displayName, @email)";
                    using (SqlCommand cmd = new SqlCommand(insertQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@username", user.Username);
                        cmd.Parameters.AddWithValue("@passwordHash", user.PasswordHash);
                        cmd.Parameters.AddWithValue("@gamesPlayed", user.GamesPlayed);
                        cmd.Parameters.AddWithValue("@gamesWon", user.GamesWon);
                        cmd.Parameters.AddWithValue("@displayName", user.DisplayName);
                        cmd.Parameters.AddWithValue("@email", user.Email);

                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
                catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601) // Lỗi vi phạm khóa chính/duy nhất
                {
                    Console.WriteLine($"Attempt to add duplicate username: {user.Username}");
                    return false; // Thêm thất bại do trùng lặp username.
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error adding user: {ex.Message}");
                    return false;
                }
            }
        }

        /// <summary>
        /// Cập nhật thông tin người dùng hiện có trong cơ sở dữ liệu.
        /// Các trường có thể cập nhật bao gồm tên người dùng, mật khẩu, số trận đã chơi/thắng, tên hiển thị và email.
        /// </summary>
        /// <param name="user">Đối tượng User chứa thông tin cập nhật (bắt buộc phải có UserID).</param>
        /// <returns>True nếu cập nhật thành công, ngược lại là False (nếu UserID không tồn tại).</returns>
        public bool UpdateUser(User user)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                try
                {
                    conn.Open();
                    string query = "UPDATE Users SET Username = @username, PasswordHash = @passwordHash, GamesPlayed = @gamesPlayed, GamesWon = @gamesWon, DisplayName = @displayName, Email = @email WHERE UserID = @userID";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@username", user.Username);
                        cmd.Parameters.AddWithValue("@passwordHash", user.PasswordHash);
                        cmd.Parameters.AddWithValue("@gamesPlayed", user.GamesPlayed);
                        cmd.Parameters.AddWithValue("@gamesWon", user.GamesWon);
                        cmd.Parameters.AddWithValue("@displayName", user.DisplayName);
                        cmd.Parameters.AddWithValue("@email", user.Email);
                        cmd.Parameters.AddWithValue("@userID", user.UserID); // Dùng UserID để xác định người dùng cần cập nhật.

                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error updating user {user.UserID}: {ex.Message}");
                    return false;
                }
            }
        }

        /// <summary>
        /// Xóa một người dùng khỏi cơ sở dữ liệu dựa trên ID của họ.
        /// </summary>
        /// <param name="userID">ID của người dùng cần xóa.</param>
        /// <returns>True nếu xóa thành công, ngược lại là False (nếu UserID không tồn tại).</returns>
        public bool DeleteUser(int userID)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                try
                {
                    conn.Open();
                    string query = "DELETE FROM Users WHERE UserID = @userID";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@userID", userID);
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error deleting user {userID}: {ex.Message}");
                    return false;
                }
            }
        }

        /// <summary>
        /// Cập nhật số trận đã chơi và số trận thắng của một người dùng.
        /// </summary>
        /// <param name="username">Tên người dùng cần cập nhật.</param>
        /// <param name="wonGame">True nếu người chơi thắng trận, False nếu thua hoặc hòa.</param>
        /// <returns>True nếu cập nhật thành công, ngược lại là False.</returns>
        public bool UpdateUserGameStats(string username, bool wonGame)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                try
                {
                    conn.Open();
                    string query = "";
                    if (wonGame)
                    {
                        query = "UPDATE Users SET GamesPlayed = GamesPlayed + 1, GamesWon = GamesWon + 1 WHERE Username = @username";
                    }
                    else // Đây là trường hợp thua hoặc hòa
                    {
                        query = "UPDATE Users SET GamesPlayed = GamesPlayed + 1 WHERE Username = @username";
                    }

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@username", username);
                        int rowsAffected = cmd.ExecuteNonQuery();
                        if (rowsAffected > 0)
                        {
                            Console.WriteLine($"[DB_LOG]: Successfully updated stats for {username}. Won: {wonGame}"); // Thêm log chi tiết
                        }
                        else
                        {
                            Console.WriteLine($"[DB_ERROR]: Failed to update stats for {username}. User not found or no change."); // Thêm log lỗi
                        }
                        return rowsAffected > 0;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[DB_EXCEPTION]: Error updating game stats for user {username}: {ex.Message}");
                    return false;
                }
            }
        }

        /// <summary>
        /// Lấy thông tin User dựa trên Username.
        /// Cần thiết để lấy GamesPlayed và GamesWon hiện tại nếu cần logic phức tạp hơn
        /// (ví dụ: cần GamesLost riêng, hoặc hiển thị tỷ lệ thắng).
        /// </summary>
        /// <param name="username">Tên đăng nhập của người dùng.</param>
        /// <returns>Đối tượng User nếu tìm thấy, ngược lại là null.</returns>
        public User GetUserByUsername(string username)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                try
                {
                    conn.Open();
                    string query = "SELECT UserID, Username, PasswordHash, GamesPlayed, GamesWon, DisplayName, Email FROM Users WHERE Username = @username";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@username", username);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new User(
                                    reader.GetInt32(reader.GetOrdinal("UserID")),
                                    reader.GetString(reader.GetOrdinal("Username")),
                                    reader.GetString(reader.GetOrdinal("DisplayName")),
                                    reader.GetString(reader.GetOrdinal("Email")),
                                    reader.GetString(reader.GetOrdinal("PasswordHash")),
                                    reader.IsDBNull(reader.GetOrdinal("GamesPlayed")) ? 0 : reader.GetInt32(reader.GetOrdinal("GamesPlayed")),
                                    reader.IsDBNull(reader.GetOrdinal("GamesWon")) ? 0 : reader.GetInt32(reader.GetOrdinal("GamesWon"))
                                );
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error getting user by username {username}: {ex.Message}");
                }
            }
            return null;
        }
    }
}
