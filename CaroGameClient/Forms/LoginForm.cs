using System;
using System.Drawing;
using System.Windows.Forms;
using CaroGameLibrary;
using CaroGameLibrary.Constant;
using CaroGameLibrary.Database;

namespace CaroGameClient.Forms
{
    /// <summary>
    /// Form đăng nhập, là cửa sổ đầu tiên khi người dùng mở ứng dụng.
    /// </summary>
    public partial class LoginForm : Form
    {
        /// <summary>
        /// Hàm khởi tạo của LoginForm.
        /// </summary>
        public LoginForm()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Xử lý sự kiện khi người dùng nhấn nút "Đăng nhập".
        /// </summary>
        private void btnLogin_Click(object sender, EventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;

            // Kiểm tra dữ liệu đầu vào.
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Please enter both username and password.", "Missing Information", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Băm mật khẩu để gửi đi.
            string passwordHash = Utils.ComputeHash(password);

            // Tạo một đối tượng client mới cho phiên đăng nhập.
            Client client = new Client();
            if (!client.ConnectToServer(Cons.SERVER_IP, Cons.SERVER_PORT))
            {
                MessageBox.Show("Could not connect to the server. Please try again later.", "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Chuẩn bị và gửi yêu cầu đăng nhập.
            SocketData request = new SocketData(SocketCommand.LOGIN_REQUEST, $"{username}|{passwordHash}", Point.Empty);
            SocketData response = client.SendRequest(request);

            // Xử lý phản hồi từ server.
            if (response == null)
            {
                MessageBox.Show("No response from the server.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                client.Close();
                return;
            }

            // Phân tích lệnh từ server để thực hiện hành động tương ứng.
            switch (response.Command)
            {
                case SocketCommand.LOGIN_SUCCESS:
                    MessageBox.Show(response.Message, "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    // Nếu đăng nhập thành công, mở MenuForm và truyền đối tượng client đã kết nối.
                    MenuForm menuForm = new MenuForm(client, username);
                    menuForm.Show();
                    this.Hide();
                    break;

                case SocketCommand.LOGIN_FAIL:
                    MessageBox.Show(response.Message, "Login Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    client.Close(); // Đóng kết nối nếu đăng nhập thất bại.
                    break;

                default:
                    MessageBox.Show("Unknown response from the server.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    client.Close();
                    break;
            }
        }

        /// <summary>
        /// Xử lý sự kiện khi người dùng nhấn nút "Đăng ký".
        /// </summary>
        private void btnRegister_Click(object sender, EventArgs e)
        {
            // Tạo một form đăng ký mới.
            RegisterForm registerForm = new RegisterForm();

            // Ẩn form đăng nhập hiện tại.
            this.Hide();

            // Hiển thị form đăng ký và chờ cho đến khi nó được đóng.
            registerForm.ShowDialog();

            // Sau khi form đăng ký đóng, hiển thị lại form đăng nhập.
            this.Show();
        }
    }
}