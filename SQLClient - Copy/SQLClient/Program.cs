using System;
using System.Net.Sockets;
using System.Text;

class Program
{
    static string server = "127.0.0.1";
    static int port = 13002;

    static void SendRequest(string request)
    {
        try
        {
            using (TcpClient client = new TcpClient(server, port))
            using (NetworkStream stream = client.GetStream())
            {
                byte[] requestBytes = Encoding.UTF8.GetBytes(request);
                stream.Write(requestBytes, 0, requestBytes.Length);

                byte[] buffer = new byte[8192]; 
                int bytesRead = stream.Read(buffer, 0, buffer.Length);
                string result = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                
                Console.WriteLine("\n--- KẾT QUẢ TỪ SERVER ---");
                Console.WriteLine(result);
                Console.WriteLine("-------------------------\n");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Lỗi Client: {ex.Message}");
        }
    }

    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;

        while (true)
        {
            Console.WriteLine("=== QUẢN LÝ SẢN PHẨM (Nortwind) ===");
            Console.WriteLine("1. Xem 10 sản phẩm mới nhất");
            Console.WriteLine("2. Tìm kiếm sản phẩm theo tên");
            Console.WriteLine("3. Thêm sản phẩm mới");
            Console.WriteLine("4. Cập nhật sản phẩm");
            Console.WriteLine("5. Xóa sản phẩm");
            Console.WriteLine("0. Thoát");
            Console.Write("Chọn chức năng: ");
            
            string choice = Console.ReadLine();
            if (choice == "0") break;

            string cmd = "";
            switch (choice)
            {
                case "1":
                    cmd = "products";
                    break;
                case "2":
                    Console.Write("Nhập tên sản phẩm cần tìm: ");
                    string nameSearch = Console.ReadLine();
                    cmd = $"search|{nameSearch}";
                    break;
                case "3":
                    Console.Write("Tên SP: "); string nameAdd = Console.ReadLine();
                    Console.Write("CategoryID: "); string catAdd = Console.ReadLine();
                    Console.Write("Đơn giá: "); string priceAdd = Console.ReadLine();
                    Console.Write("Số lượng tồn: "); string stockAdd = Console.ReadLine();
                    cmd = $"add|{nameAdd}|{catAdd}|{priceAdd}|{stockAdd}";
                    break;
                case "4":
                    Console.Write("Nhập ID sản phẩm cần sửa: "); string idUpdate = Console.ReadLine();
                    Console.Write("Tên mới: "); string nameUpd = Console.ReadLine();
                    Console.Write("CategoryID mới: "); string catUpd = Console.ReadLine();
                    Console.Write("Đơn giá mới: "); string priceUpd = Console.ReadLine();
                    Console.Write("Số lượng tồn mới: "); string stockUpd = Console.ReadLine();
                    cmd = $"update|{idUpdate}|{nameUpd}|{catUpd}|{priceUpd}|{stockUpd}";
                    break;
                case "5":
                    Console.Write("Nhập ID sản phẩm cần xóa: "); string idDel = Console.ReadLine();
                    cmd = $"delete|{idDel}";
                    break;
                default:
                    Console.WriteLine("Lựa chọn không hợp lệ!");
                    continue;
            }

            if (!string.IsNullOrEmpty(cmd))
            {
                SendRequest(cmd);
            }
        }
    }
}
