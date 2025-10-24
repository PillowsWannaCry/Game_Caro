using CaroGameLibrary.Database;
using CaroGameLibrary.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq; // Thêm using System.Linq
using System.Windows.Forms;

namespace CaroGameServer
{
    /// <summary>
    /// Lớp ServerForm đại diện cho giao diện người dùng của phần mềm quản lý Server Caro.
    /// Cho phép quản lý người dùng, xem trạng thái server và gửi thông báo.
    /// </summary>
    public partial class ServerForm : Form
    {
        // Quản lý cơ sở dữ liệu để thao tác với dữ liệu người dùng.
        private readonly DatabaseManager dbManager;
        // Danh sách người dùng được lưu trữ tạm thời (cached) để hiển thị và thao tác.
        private List<User> currentUserList;
        // Tham chiếu đến đối tượng Server chính để tương tác với logic server.
        private readonly Server caroServer;

        // Delegate để cập nhật nhật ký chat của server một cách an toàn từ các luồng khác.
        private delegate void UpdateServerChatLogDelegate(string message, Color color);

        /// <summary>
        /// Constructor của ServerForm.
        /// Khởi tạo các thành phần giao diện và thiết lập các liên kết cần thiết.
        /// </summary>
        /// <param name="serverInstance">Đối tượng Server chính đang chạy.</param>
        public ServerForm(Server serverInstance)
        {
            InitializeComponent();
            dbManager = new DatabaseManager(); 
            caroServer = serverInstance; 

            SetupDataGridView(); // Thiết lập cấu hình ban đầu cho DataGridView.
            LoadUsers(); // Tải danh sách người dùng từ cơ sở dữ liệu.
            LoadServerStatus(); // Tải và hiển thị trạng thái hiện tại của server (người chơi online, game đang diễn ra).

            // Đăng ký sự kiện khi người dùng thay đổi lựa chọn hàng trong DataGridView.
            dgvUsers.SelectionChanged += dgvUsers_SelectionChanged;

            // Đăng ký sự kiện KeyPress để chỉ cho phép nhập số vào các ô văn bản.
            txtWins.KeyPress += TextBox_KeyPress_NumbersOnly;
            txtLosses.KeyPress += TextBox_KeyPress_NumbersOnly;
        }

        /// <summary>
        /// Thiết lập cấu trúc cột cho DataGridView hiển thị danh sách người dùng.
        /// </summary>
        private void SetupDataGridView()
        {
            dgvUsers.AutoGenerateColumns = false; // Tắt tự động tạo cột.
            dgvUsers.Columns.Clear(); // Xóa tất cả các cột hiện có.

            // Thêm các cột cho thông tin người dùng.
            dgvUsers.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "User ID", DataPropertyName = "UserID", Name = "colUserID", ReadOnly = true });
            dgvUsers.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Username", DataPropertyName = "Username", Name = "colUsername" });
            dgvUsers.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Display Name", DataPropertyName = "DisplayName", Name = "colDisplayName" });
            dgvUsers.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Email", DataPropertyName = "Email", Name = "colEmail" });
            dgvUsers.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Games Played", DataPropertyName = "GamesPlayed", Name = "colGamesPlayed" });
            dgvUsers.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Games Won", DataPropertyName = "GamesWon", Name = "colGamesWon" });
        }

        /// <summary>
        /// Tải lại danh sách người dùng từ cơ sở dữ liệu và cập nhật DataGridView.
        /// </summary>
        private void LoadUsers()
        {
            try
            {
                currentUserList = dbManager.GetAllUsers(); // Lấy tất cả người dùng từ DB.
                dgvUsers.DataSource = null; // Xóa nguồn dữ liệu cũ để buộc DataGridView làm mới.
                dgvUsers.DataSource = currentUserList; // Gán nguồn dữ liệu mới.
            }
            catch (Exception ex)
            {
                // Hiển thị hộp thoại lỗi nếu có vấn đề khi tải người dùng.
                MessageBox.Show($"Error loading users: {ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Tải và hiển thị trạng thái người chơi online và các trận đấu đang diễn ra trên server.
        /// </summary>
        private void LoadServerStatus()
        {
            // Kiểm tra xem đối tượng server đã được khởi tạo chưa.
            if (caroServer == null) return;

            // --- Tải người dùng đang online ---
            List<string> onlineUsers = caroServer.GetOnlineUsernames(); // Lấy danh sách tên người dùng online từ server.
            lstOnlineUsers.Items.Clear(); // Xóa danh sách cũ.
            foreach (string user in onlineUsers)
            {
                lstOnlineUsers.Items.Add(user); // Thêm từng người dùng vào ListBox.
            }

            // --- Tải các trận đấu đang hoạt động ---
            List<string> activeGames = caroServer.GetActiveGameRoomsInfo(); // Lấy thông tin các trận đấu đang diễn ra từ server.
            lstActiveGames.Items.Clear(); // Xóa danh sách cũ.
            foreach (string game in activeGames)
            {
                lstActiveGames.Items.Add(game); // Thêm từng trận đấu vào ListBox.
            }
        }

        /// <summary>
        /// Xóa nội dung trong các trường nhập liệu trên form và đặt lại trạng thái ban đầu.
        /// </summary>
        private void ClearInputFields()
        {
            txtId.Text = string.Empty;
            txtUsername.Text = string.Empty;
            txtDisplayName.Text = string.Empty;
            txtEmail.Text = string.Empty;
            txtPassword.Text = string.Empty;
            txtWins.Text = "0";
            txtLosses.Text = "0";
            txtSearch.Text = string.Empty;
            txtUsername.ReadOnly = false; // Cho phép chỉnh sửa Username khi tạo mới hoặc xóa lựa chọn.
            txtId.ReadOnly = false; // Cho phép chỉnh sửa ID khi tạo mới hoặc xóa lựa chọn.
        }

        /// <summary>
        /// Xử lý sự kiện khi lựa chọn hàng trong DataGridView thay đổi.
        /// Cập nhật các trường nhập liệu với thông tin của người dùng được chọn.
        /// </summary>
        /// <param name="sender">Đối tượng gửi sự kiện (DataGridView).</param>
        /// <param name="e">Tham số sự kiện.</param>
        private void dgvUsers_SelectionChanged(object sender, EventArgs e)
        {
            // Kiểm tra xem có hàng nào đang được chọn không.
            if (dgvUsers.SelectedRows.Count > 0)
            {
                DataGridViewRow selectedRow = dgvUsers.SelectedRows[0]; // Lấy hàng đầu tiên được chọn.
                User selectedUser = selectedRow.DataBoundItem as User; // Lấy đối tượng User từ hàng được chọn.

                if (selectedUser != null)
                {
                    // Đổ dữ liệu người dùng vào các trường nhập liệu.
                    txtId.Text = selectedUser.UserID.ToString();
                    txtUsername.Text = selectedUser.Username;
                    txtDisplayName.Text = selectedUser.DisplayName;
                    txtEmail.Text = selectedUser.Email;
                    txtWins.Text = selectedUser.GamesWon.ToString();
                    txtLosses.Text = selectedUser.GamesPlayed.ToString(); // Lưu ý: Ban đầu là GamesPlayed cho txtLosses
                    txtPassword.Text = selectedUser.PasswordHash; // Hiển thị hash mật khẩu (cần cân nhắc bảo mật)
                    txtUsername.ReadOnly = true; // Khóa Username để tránh thay đổi khi cập nhật người dùng hiện có.
                    txtId.ReadOnly = true; // Khóa User ID để tránh thay đổi.
                }
            }
            else
            {
                // Nếu không có hàng nào được chọn, xóa sạch các trường nhập liệu.
                ClearInputFields();
            }
        }

        /// <summary>
        /// Xử lý sự kiện Click cho nút "Add User".
        /// Thêm người dùng mới vào cơ sở dữ liệu.
        /// </summary>
        /// <param name="sender">Đối tượng gửi sự kiện (Button).</param>
        /// <param name="e">Tham số sự kiện.</param>
        private void btnAdd_Click(object sender, EventArgs e)
        {
            try
            {
                // Kiểm tra các trường bắt buộc cho người dùng mới.
                if (string.IsNullOrEmpty(txtUsername.Text) || string.IsNullOrEmpty(txtDisplayName.Text) || string.IsNullOrEmpty(txtEmail.Text) || string.IsNullOrEmpty(txtPassword.Text))
                {
                    MessageBox.Show("Please fill in Username, Display Name, Email, and Password for new user.", "Missing Information", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                User newUser = new User();
                newUser.Username = txtUsername.Text.Trim();
                newUser.DisplayName = txtDisplayName.Text.Trim();
                newUser.Email = txtEmail.Text.Trim();
                newUser.PasswordHash = Utils.ComputeHash(txtPassword.Text); // Hash mật khẩu trước khi lưu.
                newUser.GamesWon = int.Parse(txtWins.Text);
                newUser.GamesPlayed = int.Parse(txtLosses.Text);

                if (dbManager.AddUser(newUser))
                {
                    MessageBox.Show("User added successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadUsers(); 
                    ClearInputFields(); 
                }
                else
                {
                    MessageBox.Show("Failed to add user. Username might already exist.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (FormatException)
            {
                MessageBox.Show("Please enter valid numbers for Games Won and Games Played.", "Input Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Xử lý sự kiện Click cho nút "Update User".
        /// Cập nhật thông tin của người dùng hiện có trong cơ sở dữ liệu.
        /// </summary>
        /// <param name="sender">Đối tượng gửi sự kiện (Button).</param>
        /// <param name="e">Tham số sự kiện.</param>
        private void btnUpdate_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtId.Text))
            {
                MessageBox.Show("Please select a user to update or enter an ID.", "No User Selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                User updatedUser = new User();
                updatedUser.UserID = int.Parse(txtId.Text);
                updatedUser.Username = txtUsername.Text.Trim();
                updatedUser.DisplayName = txtDisplayName.Text.Trim();
                updatedUser.Email = txtEmail.Text.Trim();

                string newPassword = txtPassword.Text;
                if (!string.IsNullOrEmpty(newPassword))
                {
                    // Nếu có mật khẩu mới, hash nó.
                    updatedUser.PasswordHash = Utils.ComputeHash(newPassword);
                }
                else
                {
                    // Nếu không có mật khẩu mới, giữ lại mật khẩu cũ từ dữ liệu gốc.
                    User originalUser = currentUserList.Find(u => u.UserID == updatedUser.UserID);
                    if (originalUser != null)
                    {
                        updatedUser.PasswordHash = originalUser.PasswordHash;
                    }
                    else
                    {
                        MessageBox.Show("Original user data not found. Please provide a new password if you are updating, or re-select the user.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                }

                updatedUser.GamesWon = int.Parse(txtWins.Text);
                updatedUser.GamesPlayed = int.Parse(txtLosses.Text); 

                if (dbManager.UpdateUser(updatedUser))
                {
                    MessageBox.Show("User updated successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadUsers(); 
                    ClearInputFields(); 
                }
                else
                {
                    MessageBox.Show("Failed to update user. User ID not found.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (FormatException)
            {
                MessageBox.Show("Please enter valid numbers for Games Won and Games Played.", "Input Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Xử lý sự kiện Click cho nút "Delete User".
        /// Xóa người dùng đã chọn khỏi cơ sở dữ liệu.
        /// </summary>
        /// <param name="sender">Đối tượng gửi sự kiện (Button).</param>
        /// <param name="e">Tham số sự kiện.</param>
        private void btnDelete_Click(object sender, EventArgs e)
        {
            // Kiểm tra xem User ID có được cung cấp không.
            if (string.IsNullOrEmpty(txtId.Text))
            {
                MessageBox.Show("Please select a user to delete or enter an ID.", "No User Selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Yêu cầu xác nhận trước khi xóa.
            if (MessageBox.Show("Are you sure you want to delete this user?", "Confirm Deletion", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                try
                {
                    int userIdToDelete = int.Parse(txtId.Text);
                    if (dbManager.DeleteUser(userIdToDelete))
                    {
                        MessageBox.Show("User deleted successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        LoadUsers(); 
                        ClearInputFields(); 
                    }
                    else
                    {
                        MessageBox.Show("Failed to delete user. User ID not found.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
                catch (FormatException)
                {
                    MessageBox.Show("Invalid User ID. Please enter a valid number.", "Input Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"An error occurred: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        /// <summary>
        /// Xử lý sự kiện Click cho nút "Clear Fields".
        /// Xóa sạch tất cả các trường nhập liệu trên form.
        /// </summary>
        /// <param name="sender">Đối tượng gửi sự kiện (Button).</param>
        /// <param name="e">Tham số sự kiện.</param>
        private void btnClear_Click(object sender, EventArgs e)
        {
            ClearInputFields(); // Gọi lại phương thức dùng chung.
        }

        /// <summary>
        /// Xử lý sự kiện Click cho nút "Search".
        /// Tìm kiếm người dùng dựa trên từ khóa và cập nhật DataGridView.
        /// </summary>
        /// <param name="sender">Đối tượng gửi sự kiện (Button).</param>
        /// <param name="e">Tham số sự kiện.</param>
        private void btnSearch_Click(object sender, EventArgs e)
        {
            string searchTerm = txtSearch.Text.Trim();
            // Nếu từ khóa tìm kiếm rỗng, tải lại tất cả người dùng.
            if (string.IsNullOrEmpty(searchTerm))
            {
                LoadUsers();
                return;
            }

            try
            {
                List<User> searchResults = dbManager.SearchUsers(searchTerm); // Thực hiện tìm kiếm.
                dgvUsers.DataSource = null; // Xóa nguồn dữ liệu cũ.
                dgvUsers.DataSource = searchResults; // Gán kết quả tìm kiếm.
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error searching users: {ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Xử lý sự kiện KeyPress cho ô nhập liệu.
        /// Tìm kiếm nếu phím Enter được nhấn.
        /// </summary>
        private void txtSearch_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter) // Kiểm tra nếu phím Enter được nhấn.
            {
                btnSearch_Click(sender, e); // Gọi sự kiện Click của nút tìm kiếm.
                e.Handled = true;
            }
        }

        /// <summary>
        /// Xử lý sự kiện Click cho nút "Refresh Data" (Refresh dữ liệu người dùng).
        /// Xóa trường tìm kiếm, tải lại tất cả người dùng và cập nhật trạng thái server.
        /// </summary>
        /// <param name="sender">Đối tượng gửi sự kiện (Button).</param>
        /// <param name="e">Tham số sự kiện.</param>
        private void btnRefresh_Click(object sender, EventArgs e)
        {
            txtSearch.Text = string.Empty; // Xóa nội dung tìm kiếm.
            LoadUsers(); // Tải lại danh sách người dùng từ DB.
            LoadServerStatus(); // Tải lại cả trạng thái server (người chơi online, game đang diễn ra).
        }

        /// <summary>
        /// Xử lý sự kiện Click cho nút "Refresh Server Status".
        /// Chỉ tải lại trạng thái người chơi online và các trận đấu đang diễn ra.
        /// </summary>
        /// <param name="sender">Đối tượng gửi sự kiện (Button).</param>
        /// <param name="e">Tham số sự kiện.</param>
        private void btnStatusRefresh_Click(object sender, EventArgs e)
        {
            LoadServerStatus(); // Gọi phương thức tải trạng thái server.
        }

        /// <summary>
        /// Xử lý sự kiện KeyPress cho các TextBox.
        /// Chỉ cho phép nhập các ký tự số và các phím điều khiển (ví dụ: Backspace, Delete).
        /// </summary>
        /// <param name="sender">Đối tượng gửi sự kiện (TextBox).</param>
        /// <param name="e">Tham số sự kiện KeyPress.</param>
        private void TextBox_KeyPress_NumbersOnly(object sender, KeyPressEventArgs e)
        {
            // Nếu ký tự không phải là số và không phải là ký tự điều khiển, ngăn không cho nó được nhập.
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
            {
                e.Handled = true; // Đánh dấu sự kiện đã được xử lý.
            }
        }

        /// <summary>
        /// Cập nhật nhật ký chat trên form server một cách an toàn từ các luồng.
        /// Phương thức này sử dụng Invoke để đảm bảo cập nhật UI trên luồng chính.
        /// </summary>
        /// <param name="message">Nội dung tin nhắn cần hiển thị.</param>
        /// <param name="color">Màu của tin nhắn.</param>
        public void UpdateServerChatLog(string message, Color color)
        {
            // Kiểm tra xem cuộc gọi có cần Invoke để chuyển sang luồng UI chính hay không.
            if (rtbServerChatLog.InvokeRequired)
            {
                // Nếu đang ở luồng khác, Invoke delegate để thực hiện cập nhật trên luồng UI.
                rtbServerChatLog.Invoke(new UpdateServerChatLogDelegate(UpdateServerChatLog), message, color);
            }
            else
            {
                // Nếu đã ở trên luồng UI, cập nhật RichTextBox trực tiếp.
                rtbServerChatLog.SelectionStart = rtbServerChatLog.TextLength; // Đặt con trỏ ở cuối văn bản.
                rtbServerChatLog.SelectionLength = 0; // Đặt độ dài lựa chọn là 0.

                rtbServerChatLog.SelectionColor = color; // Đặt màu cho văn bản mới.
                rtbServerChatLog.AppendText($"{message}{Environment.NewLine}"); // Thêm tin nhắn và xuống dòng.
                rtbServerChatLog.ScrollToCaret(); // Tự động cuộn xuống cuối để hiển thị tin nhắn mới nhất.
            }
        }

        /// <summary>
        /// Xử lý sự kiện Click cho nút "Send Announcement".
        /// Gửi một thông báo từ server đến tất cả các client đang ở sảnh chờ.
        /// </summary>
        /// <param name="sender">Đối tượng gửi sự kiện (Button).</param>
        /// <param name="e">Tham số sự kiện.</param>
        private void btnSendAnnouncement_Click(object sender, EventArgs e)
        {
            string message = txtServerAnnouncement.Text.Trim();
            if (!string.IsNullOrEmpty(message))
            {
                // Kiểm tra xem đối tượng server đã được khởi tạo chưa.
                if (caroServer != null)
                {
                    caroServer.SendServerAnnouncement(message); // Gửi thông báo thông qua đối tượng server.
                    MessageBox.Show("Announcement sent to all clients in the lobby.", "Server Announcement", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    txtServerAnnouncement.Clear(); // Xóa nội dung trong trường thông báo sau khi gửi.
                }
                else
                {
                    MessageBox.Show("Server is not initialized.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                MessageBox.Show("Please enter the announcement message.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// <summary>
        /// Xử lý sự kiện KeyPress cho ô nhập liệu.
        /// Gửi tin nhắn nếu phím Enter được nhấn.
        /// </summary>
        private void txtServerAnnouncement_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter) // Kiểm tra nếu phím Enter được nhấn.
            {
                btnSendAnnouncement_Click(sender, e); // Gọi sự kiện Click của nút gửi thông báo.
                e.Handled = true;
            }
        }
    }
}
