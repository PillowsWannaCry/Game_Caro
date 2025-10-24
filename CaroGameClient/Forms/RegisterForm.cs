using CaroGameLibrary;
using CaroGameLibrary.Constant;
using CaroGameLibrary.Database;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace CaroGameClient.Forms
{
    /// <summary>
    /// Form cho phép người dùng đăng ký tài khoản mới.
    /// </summary>
    public partial class RegisterForm : Form
    {
        /// <summary>
        /// Hàm khởi tạo của RegisterForm.
        /// </summary>
        public RegisterForm()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Xử lý sự kiện khi người dùng nhấn nút "Đăng ký".
        /// </summary>
        private void btnRegister_Click(object sender, EventArgs e)
        {
            // Lấy dữ liệu từ các ô textbox.
            string username = txtUsername.Text.Trim();
            string displayName = txtDisplayName.Text.Trim();
            string email = txtEmail.Text.Trim();
            string password = txtPassword.Text;
            string confirmPassword = txtConfirmPassword.Text;

            // Kiểm tra dữ liệu đầu vào.
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(displayName) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Please fill in all required fields.", "Missing Information", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (password != confirmPassword)
            {
                MessageBox.Show("Passwords do not match!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Sử dụng try-finally để đảm bảo nút đăng ký luôn được kích hoạt lại.
            try
            {
                btnRegister.Enabled = false;

                // Băm mật khẩu.
                string passwordHash = Utils.ComputeHash(password);

                // Tạo client và kết nối đến server.
                Client client = new Client();
                if (!client.ConnectToServer(Cons.SERVER_IP, Cons.SERVER_PORT))
                {
                    MessageBox.Show("Could not connect to the server. Please try again later.", "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Chuẩn bị và gửi yêu cầu đăng ký.
                string message = $"{username}|{displayName}|{email}|{passwordHash}";
                SocketData request = new SocketData(SocketCommand.REGISTER_REQUEST, message, System.Drawing.Point.Empty);
                SocketData response = client.SendRequest(request);

                // Xử lý phản hồi từ server.
                if (response == null)
                {
                    MessageBox.Show("No response from the server.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    client.Close();
                    return;
                }

                // Phân tích lệnh từ server.
                switch (response.Command)
                {
                    case SocketCommand.REGISTER_SUCCESS:
                        MessageBox.Show(response.Message, "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        this.DialogResult = DialogResult.OK; 
                        client.Close();
                        this.Close(); 
                        break;

                    case SocketCommand.REGISTER_FAIL:
                        MessageBox.Show(response.Message, "Registration Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        client.Close();
                        break;

                    default:
                        MessageBox.Show("Unknown response from the server.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        client.Close();
                        break;
                }
            }
            finally
            {
                // Kích hoạt lại nút đăng ký dù quá trình thành công hay thất bại.
                btnRegister.Enabled = true;
            }
        }

        /// <summary>
        /// Xử lý sự kiện khi người dùng nhấn nút "Hủy".
        /// </summary>
        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}