using CaroGameLibrary;
using System;
using System.IO;
using System.Net.Sockets;
using System.Runtime.Serialization.Formatters.Binary;

namespace CaroGameServer
{
    /// <summary>
    /// Lớp xử lý giao tiếp cho một client duy nhất kết nối đến server.
    /// Mỗi đối tượng của lớp này sẽ chạy trên một luồng (Thread) riêng.
    /// </summary>
    public class ClientHandler
    {
        // Các trường dữ liệu riêng tư
        /// <summary>
        /// Đối tượng TCP client đại diện cho kết nối từ người dùng.
        /// </summary>
        private TcpClient tcpClient;

        /// <summary>
        /// Tham chiếu đến đối tượng Server chính để có thể gọi các phương thức xử lý chung.
        /// </summary>
        private Server server;

        /// <summary>
        /// Luồng dữ liệu để gửi và nhận thông tin với client.
        /// </summary>
        private NetworkStream stream;

        // Các thuộc tính công khai
        /// <summary>
        /// Địa chỉ IP và cổng của client, dùng để nhận dạng.
        /// </summary>
        public string ClientAddress { get; private set; }

        /// <summary>
        /// Tên người dùng của client sau khi đăng nhập thành công.
        /// </summary>
        public string Username { get; set; }

        /// <summary>
        /// Trạng thái kết nối của client. True nếu đang kết nối, False nếu không.
        /// </summary>
        public bool IsConnected { get; set; }

        /// <summary>
        /// Trạng thái game của client. True nếu đang trong game, False nếu không.
        /// </summary>
        public bool IsInGame { get; set; }

        /// <summary>
        /// Hàm khởi tạo một trình xử lý client mới.
        /// </summary>
        /// <param name="tcpClient">Kết nối TCP của client.</param>
        /// <param name="server">Đối tượng server chính.</param>
        public ClientHandler(TcpClient tcpClient, Server server)
        {
            this.tcpClient = tcpClient;
            this.server = server;
            this.stream = tcpClient.GetStream();
            this.ClientAddress = tcpClient.Client.RemoteEndPoint.ToString();
            this.IsConnected = true; // Ban đầu client được coi là đã kết nối.
            this.IsInGame = false;   // Ban đầu client không ở trong game.
        }

        /// <summary>
        /// Vòng lặp chính để lắng nghe dữ liệu từ client.
        /// Phương thức này chạy trên một luồng riêng và sẽ tiếp tục cho đến khi client ngắt kết nối.
        /// </summary>
        public void Run()
        {
            try
            {
                while (true)
                {
                    byte[] buffer = new byte[1024 * 5];
                    int bytesRead = stream.Read(buffer, 0, buffer.Length);

                    if (bytesRead == 0) break; // Client disconnected gracefully

                    SocketData receivedData = DeserializeData(buffer);
                    server.ProcessClientRequest(receivedData, this);
                }
            }
            catch (Exception ex)
            {
                // Việc dọn dẹp sẽ được thực hiện trong khối finally.
                Console.WriteLine($"ClientHandler {ClientAddress} error: {ex.Message}");
            }
            finally
            {
                // Đảm bảo client được xóa khỏi danh sách của server và kết nối được đóng lại.
                server.RemoveClient(this); 
                tcpClient.Close(); // Đóng kết nối TCP client.
                Console.WriteLine($"ClientHandler {ClientAddress} connection closed."); // Thêm log
            }
        }

        /// <summary>
        /// Gửi một đối tượng SocketData đến client này.
        /// </summary>
        /// <param name="data">Dữ liệu cần gửi.</param>
        public void Send(SocketData data)
        {
            try
            {
                // Chuyển đổi đối tượng SocketData thành mảng byte.
                byte[] responseBytes = SerializeData(data);
                // Ghi mảng byte vào luồng mạng để gửi đến client.
                stream.Write(responseBytes, 0, responseBytes.Length);
                stream.Flush(); // Đảm bảo dữ liệu được gửi đi ngay lập tức.
            }
            catch (IOException ex)
            {
                // Xử lý lỗi IO (ví dụ: kết nối bị ngắt).
                Console.WriteLine($"Failed to send data to client {ClientAddress}: {ex.Message}. Removing client.");
                server.RemoveClient(this); // Xóa client khỏi server nếu gửi thất bại do lỗi IO.
            }
            catch (Exception ex)
            {
                // Xử lý các lỗi không mong muốn khác trong quá trình gửi dữ liệu.
                Console.WriteLine($"Unexpected error sending data to client {ClientAddress}: {ex.Message}");
            }
        }

        /// <summary>
        /// Chuyển đổi một đối tượng SocketData thành một mảng byte để gửi đi.
        /// </summary>
        /// <param name="data">Đối tượng cần chuyển đổi.</param>
        /// <returns>Mảng byte tương ứng.</returns>
        private byte[] SerializeData(SocketData data)
        {
            // Sử dụng MemoryStream để ghi dữ liệu vào bộ nhớ.
            using (MemoryStream ms = new MemoryStream())
            {
                BinaryFormatter formatter = new BinaryFormatter(); // Sử dụng BinaryFormatter để tuần tự hóa.
                formatter.Serialize(ms, data); // Tuần tự hóa đối tượng vào MemoryStream.
                return ms.ToArray(); // Chuyển MemoryStream thành mảng byte.
            }
        }

        /// <summary>
        /// Chuyển đổi một mảng byte nhận được thành một đối tượng SocketData.
        /// </summary>
        /// <param name="data">Mảng byte cần chuyển đổi.</param>
        /// <returns>Đối tượng SocketData tương ứng.</returns>
        private SocketData DeserializeData(byte[] data)
        {
            // Sử dụng MemoryStream để đọc dữ liệu từ mảng byte.
            using (MemoryStream ms = new MemoryStream(data))
            {
                BinaryFormatter formatter = new BinaryFormatter(); // Sử dụng BinaryFormatter để giải tuần tự hóa.
                return (SocketData)formatter.Deserialize(ms); // Giải tuần tự hóa mảng byte thành đối tượng SocketData.
            }
        }
    }
}
