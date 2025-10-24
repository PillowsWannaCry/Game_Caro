using System;
using System.IO;
using System.Net.Sockets;
using System.Runtime.Serialization.Formatters.Binary;
using CaroGameLibrary;

namespace CaroGameClient
{
    /// <summary>
    /// Lớp quản lý kết nối và giao tiếp hai chiều với server phía Client.
    /// </summary>
    public class Client
    {
        // Các trường dữ liệu riêng tư
        /// <summary>
        /// Đối tượng TCP client để quản lý kết nối.
        /// </summary>
        private TcpClient client;

        /// <summary>
        /// Luồng dữ liệu để gửi và nhận thông tin với server.
        /// </summary>
        private NetworkStream stream;

        /// <summary>
        /// Thực hiện kết nối đến server với địa chỉ IP và cổng được chỉ định.
        /// </summary>
        /// <param name="ip">Địa chỉ IP của server.</param>
        /// <param name="port">Cổng của server.</param>
        /// <returns>True nếu kết nối thành công, ngược lại là False.</returns>
        public bool ConnectToServer(string ip, int port)
        {
            try
            {
                client = new TcpClient(ip, port); // Khởi tạo một đối tượng TcpClient và cố gắng kết nối.
                stream = client.GetStream();     // Lấy NetworkStream để giao tiếp dữ liệu.
                return true; // Trả về true nếu kết nối thành công.
            }
            // Bắt tất cả các lỗi có thể xảy ra khi kết nối (ví dụ: server không hoạt động, địa chỉ sai).
            catch
            {
                return false; // Trả về false nếu kết nối thất bại.
            }
        }

        /// <summary>
        /// Gửi một yêu cầu đến server và chờ nhận phản hồi ngay lập tức (cơ chế đồng bộ).
        /// Phương thức này sẽ bị chặn cho đến khi nhận được phản hồi hoặc xảy ra lỗi.
        /// </summary>
        /// <param name="request">Đối tượng SocketData chứa yêu cầu cần gửi.</param>
        /// <returns>Đối tượng SocketData là phản hồi từ server, hoặc null nếu có lỗi hoặc kết nối không hợp lệ.</returns>
        public SocketData SendRequest(SocketData request)
        {
            try
            {
                // Kiểm tra xem client đã được khởi tạo và kết nối chưa.
                if (client == null || !client.Connected)
                {
                    return null; // Trả về null nếu không có kết nối hợp lệ.
                }

                // Tuần tự hóa đối tượng yêu cầu thành mảng byte và gửi đi.
                byte[] requestBytes = SerializeData(request);
                stream.Write(requestBytes, 0, requestBytes.Length); // Ghi dữ liệu vào luồng mạng.

                // Khởi tạo bộ đệm để đọc phản hồi từ server.
                byte[] buffer = new byte[1024 * 5]; // Tăng kích thước buffer để tránh lỗi tràn bộ đệm
                int bytesRead = stream.Read(buffer, 0, buffer.Length); // Đọc dữ liệu phản hồi.

                // Giải tuần tự hóa dữ liệu nhận được thành đối tượng SocketData và trả về.
                return bytesRead > 0 ? DeserializeData(buffer) : null;
            }
            // Lỗi IOException thường xảy ra khi stream bị đóng đột ngột (do mất kết nối với server).
            catch (IOException)
            {
                // Có thể thêm logic xử lý ngắt kết nối tại đây nếu cần thiết,
                // ví dụ: thông báo cho người dùng, đóng tài nguyên.
                return null; // Trả về null khi có lỗi IO.
            }
            // Bắt các ngoại lệ tổng quát khác có thể xảy ra.
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// Gửi dữ liệu đến server mà không cần chờ phản hồi (cơ chế không đồng bộ).
        /// </summary>
        /// <param name="data">Dữ liệu cần gửi.</param>
        public void Send(SocketData data)
        {
            try
            {
                // Kiểm tra xem client đã được khởi tạo và kết nối chưa.
                if (client != null && client.Connected)
                {
                    // Tuần tự hóa đối tượng dữ liệu thành mảng byte và gửi đi.
                    byte[] requestBytes = SerializeData(data);
                    stream.Write(requestBytes, 0, requestBytes.Length); // Ghi dữ liệu vào luồng mạng.
                    stream.Flush(); // Đảm bảo dữ liệu được gửi đi ngay lập tức.
                }
            }
            // Bắt lỗi IOException khi gửi dữ liệu (thường là do mất kết nối).
            catch (IOException)
            {
                // Nếu có lỗi khi gửi (mất kết nối), đóng kết nối để dọn dẹp tài nguyên.
                Close();
            }
            // Bắt các ngoại lệ tổng quát khác có thể xảy ra.
            catch (Exception)
            {
                // Có thể ghi log lỗi ở đây.
            }
        }

        /// <summary>
        /// Nhận dữ liệu từ server (chế độ đồng bộ, sẽ block cho đến khi có dữ liệu hoặc lỗi).
        /// </summary>
        /// <returns>Đối tượng SocketData nhận được, hoặc null nếu có lỗi hoặc kết nối bị đóng.</returns>
        public SocketData Receive()
        {
            try
            {
                if (client == null || !client.Connected)
                {
                    // Trả về null ngay lập tức nếu không kết nối, tránh lỗi trên stream
                    return null;
                }
                // Khởi tạo bộ đệm để đọc dữ liệu.
                byte[] buffer = new byte[1024 * 5]; // Tăng kích thước buffer để tránh lỗi tràn bộ đệm
                int bytesRead = stream.Read(buffer, 0, buffer.Length); // Đọc dữ liệu từ luồng mạng.

                if (bytesRead == 0) // Kết nối bị đóng một cách duyên dáng từ phía server
                {
                    Console.WriteLine("[Client Receive]: Server closed connection gracefully.");
                    Close(); // Đóng client của mình
                    return null;
                }

                return DeserializeData(buffer);
            }
            // Bắt lỗi IOException khi nhận dữ liệu (thường là do mất kết nối).
            catch (IOException)
            {
                // Có thể thêm logic xử lý ngắt kết nối tại đây.
                return null; // Trả về null khi có lỗi IO.
            }
            // Bắt các ngoại lệ tổng quát khác có thể xảy ra.
            catch (Exception)
            {
                Close();
                return null;
            }
        }

        /// <summary>
        /// Đóng kết nối và giải phóng các tài nguyên liên quan (NetworkStream, TcpClient).
        /// </summary>
        public void Close()
        {
            // Đóng NetworkStream nếu nó tồn tại.
            if (stream != null)
                stream.Close();
            // Đóng TcpClient nếu nó tồn tại.
            if (client != null)
                client.Close();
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
                BinaryFormatter formatter = new BinaryFormatter(); // Sử dụng BinaryFormatter để tuần tự hóa đối tượng.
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
                // Đảm bảo con trỏ của MemoryStream ở đầu trước khi giải tuần tự hóa.
                ms.Position = 0;
                return (SocketData)formatter.Deserialize(ms); // Giải tuần tự hóa mảng byte thành đối tượng SocketData.
            }
        }
    }
}
