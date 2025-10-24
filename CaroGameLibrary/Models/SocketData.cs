using System;
using System.Drawing;

namespace CaroGameLibrary
{
    /// <summary>
    /// Lớp đại diện cho gói dữ liệu được truyền qua lại giữa Server và Client.
    /// Nó chứa lệnh, thông điệp và dữ liệu tọa độ.
    /// </summary>
    [Serializable] // Thuộc tính này là bắt buộc để đối tượng có thể được mã hóa bởi BinaryFormatter.
    public class SocketData
    {
        /// <summary>
        /// Lệnh chính để server hoặc client biết phải làm gì.
        /// </summary>
        public SocketCommand Command { get; set; }

        /// <summary>
        /// Thông điệp dạng chuỗi, dùng để chứa thông tin phụ như tin nhắn, tên người dùng, v.v.
        /// </summary>
        public string Message { get; set; }

        /// <summary>
        /// Tọa độ điểm trên bàn cờ, sử dụng cho các lệnh liên quan đến nước đi.
        /// </summary>
        public Point Point { get; set; }

        /// <summary>
        /// Khởi tạo một đối tượng SocketData mới.
        /// </summary>
        /// <param name="command">Lệnh cần thực thi.</param>
        /// <param name="message">Thông điệp đi kèm.</param>
        /// <param name="point">Tọa độ đi kèm.</param>
        public SocketData(SocketCommand command, string message, Point point)
        {
            this.Command = command;
            this.Message = message;
            this.Point = point;
        }
    }

    /// <summary>
    /// Định nghĩa các loại lệnh được sử dụng trong giao thức giao tiếp của game.
    /// </summary>
    public enum SocketCommand
    {
        // --- Lệnh về Xác thực & Người dùng ---

        /// <summary>
        /// (Client -> Server) Yêu cầu đăng nhập với username và password.
        /// </summary>
        LOGIN_REQUEST,
        /// <summary>
        /// (Server -> Client) Thông báo đăng nhập thành công.
        /// </summary>
        LOGIN_SUCCESS,
        /// <summary>
        /// (Server -> Client) Thông báo đăng nhập thất bại.
        /// </summary>
        LOGIN_FAIL,
        /// <summary>
        /// (Client -> Server) Yêu cầu đăng ký tài khoản mới.
        /// </summary>
        REGISTER_REQUEST,
        /// <summary>
        /// (Server -> Client) Thông báo đăng ký thành công.
        /// </summary>
        REGISTER_SUCCESS,
        /// <summary>
        /// (Server -> Client) Thông báo đăng ký thất bại.
        /// </summary>
        REGISTER_FAIL,

        // --- Lệnh về Sảnh chờ & Ghép trận ---

        /// <summary>
        /// (Client -> Server) Yêu cầu lấy danh sách người chơi đang rảnh.
        /// </summary>
        GET_PLAYER_LIST,
        /// <summary>
        /// (Server -> Client) Gửi danh sách người chơi đã được cập nhật.
        /// </summary>
        PLAYER_LIST_UPDATE,
        /// <summary>
        /// (Client -> Server) Yêu cầu tìm một trận đấu ngẫu nhiên.
        /// </summary>
        FIND_GAME,
        /// <summary>
        /// (Client -> Server) Yêu cầu hủy tìm một trận đấu ngẫu nhiên.
        /// </summary>
        CANCEL_FIND_GAME,
        /// <summary>
        /// (Server -> Client) Thông báo rằng client đang ở trong hàng đợi tìm trận.
        /// </summary>
        WAITING_FOR_PLAYER,
        /// <summary>
        /// (Client -> Server) Gửi lời thách đấu đến một người chơi cụ thể.
        /// </summary>
        CHALLENGE_PLAYER,
        /// <summary>
        /// (Server -> Client) Chuyển tiếp lời thách đấu đến người chơi bị thách đấu.
        /// </summary>
        INCOMING_CHALLENGE,
        /// <summary>
        /// (Client -> Server) Phản hồi một lời thách đấu (chấp nhận/từ chối).
        /// </summary>
        CHALLENGE_RESPONSE,
        /// <summary>
        /// (Server -> Client) Thông báo cho người thách đấu rằng lời mời đã bị từ chối.
        /// </summary>
        CHALLENGE_DECLINED,

        // --- Lệnh trong Trận đấu ---

        /// <summary>
        /// (Server -> Client) Thông báo trận đấu bắt đầu.
        /// </summary>
        START_GAME,
        /// <summary>
        /// (Client <-> Server) Gửi tọa độ một nước đi.
        /// </summary>
        SEND_POINT,
        /// <summary>
        /// (Client -> Server) Yêu cầu đầu hàng.
        /// </summary>
        SURRENDER,
        /// <summary>
        /// (Server -> Client) Thông báo hết thời gian.
        /// </summary>
        TIME_OUT,
        /// <summary>
        /// (Server -> Client) Thông báo trận đấu kết thúc (thắng/thua).
        /// </summary>
        END_GAME,
        /// <summary>
        /// (Server -> Client) Thông báo đối thủ đã thoát khỏi trận đấu.
        /// </summary>
        OPPONENT_QUIT,

        // --- Lệnh về Gợi ý AI ---

        /// <summary>
        /// (Client -> Server) Yêu cầu gợi ý nước đi từ AI.
        /// </summary>
        REQUEST_HINT,
        /// <summary>
        /// (Server -> Client) Gửi nước đi gợi ý từ AI.
        /// </summary>
        SEND_HINT,

        // --- Lệnh Chung ---

        /// <summary>
        /// (Client -> Server) Gửi một tin nhắn trò chuyện (chưa được cài đặt trong logic hiện tại).
        /// </summary>
        SEND_MESSAGE,
        /// <summary>
        /// (Server -> Client) Một tin nhắn trò chuyện từ client khác (hiện tại, đây sẽ là cho tin nhắn sảnh chờ).
        /// </summary>
        CHAT_MESSAGE,
        /// <summary>
        /// (Server -> Client) Một thông báo/phát sóng từ máy chủ.
        /// </summary>
        SERVER_ANNOUNCE,
        /// <summary>
        /// (Server -> Client) Tin nhắn trò chuyện sảnh chờ đã được gửi.
        /// </summary>
        LOBBY_CHAT_MESSAGE_SENT,
        /// <summary>
        /// (Server -> Client) Gửi một thông báo chung.
        /// </summary>
        NOTIFY,
        /// <summary>
        /// (Client -> Server) Thông báo client chuẩn bị ngắt kết nối.
        /// </summary>
        QUIT
    }
}
