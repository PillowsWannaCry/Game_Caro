using System.Drawing; // Cần thiết cho kiểu dữ liệu Image

namespace CaroGameLibrary.Models
{
    /// <summary>
    /// Lớp Player đại diện cho một người chơi trong game Caro,
    /// bao gồm tên và ký hiệu (quân cờ) của họ.
    /// </summary>
    public class Player
    {
        // Trường private để lưu trữ tên người chơi.
        private string name;
        // Trường private để lưu trữ ký hiệu (hình ảnh quân cờ) của người chơi.
        private Image mark;

        /// <summary>
        /// Thuộc tính công khai để truy cập và thiết lập tên của người chơi.
        /// </summary>
        public string Name
        {
            get => name;
            set => name = value;
        }

        /// <summary>
        /// Thuộc tính công khai để truy cập và thiết lập ký hiệu (hình ảnh quân cờ) của người chơi.
        /// </summary>
        public Image Mark
        {
            get => mark;
            set => mark = value;
        }

        /// <summary>
        /// Hàm khởi tạo cho lớp Player.
        /// Khởi tạo một đối tượng người chơi mới với tên và ký hiệu quân cờ đã cho.
        /// </summary>
        /// <param name="name">Tên của người chơi.</param>
        /// <param name="mark">Hình ảnh đại diện cho quân cờ của người chơi (ví dụ: 'X' hoặc 'O').</param>
        public Player(string name, Image mark)
        {
            this.Name = name; // Gán tên người chơi thông qua thuộc tính.
            this.Mark = mark; // Gán ký hiệu quân cờ thông qua thuộc tính.
        }
    }
}
