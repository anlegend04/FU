using System;
using System.Data.SqlClient;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

class Program
{
    static string connectionString = @"Data Source=AL\TRUNGAN;Initial Catalog=Nortwind;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;";

    static void ProcessClient(object parm)
    {
        TcpClient client = parm as TcpClient;
        NetworkStream stream = null;

        try
        {
            stream = client.GetStream();
            byte[] buffer = new byte[4096];
            int bytesRead = stream.Read(buffer, 0, buffer.Length);
            
            if (bytesRead == 0) return;

            string fullRequest = Encoding.UTF8.GetString(buffer, 0, bytesRead).Trim();
            Console.WriteLine($"Client yêu cầu: {fullRequest}");

            string[] parts = fullRequest.Split('|');
            string command = parts[0].ToLower();
            string response = "";

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    string sql = "";
                    SqlCommand sqlCommand = new SqlCommand();
                    sqlCommand.Connection = connection;

                    bool isQuery = false;

                    switch (command)
                    {
                        case "search":
                            sql = "SELECT ProductID, ProductName, CategoryID, UnitPrice, UnitsInStock FROM Products WHERE ProductName LIKE @name";
                            sqlCommand.Parameters.AddWithValue("@name", "%" + (parts.Length > 1 ? parts[1] : "") + "%");
                            isQuery = true;
                            break;

                        case "add":
                            sql = "INSERT INTO Products (ProductName, CategoryID, UnitPrice, UnitsInStock) VALUES (@name, @catId, @price, @stock)";
                            sqlCommand.Parameters.AddWithValue("@name", parts[1]);
                            sqlCommand.Parameters.AddWithValue("@catId", int.Parse(parts[2]));
                            sqlCommand.Parameters.AddWithValue("@price", decimal.Parse(parts[3]));
                            sqlCommand.Parameters.AddWithValue("@stock", int.Parse(parts[4]));
                            break;

                        case "update":
                            sql = "UPDATE Products SET ProductName=@name, CategoryID=@catId, UnitPrice=@price, UnitsInStock=@stock WHERE ProductID=@id";
                            sqlCommand.Parameters.AddWithValue("@id", int.Parse(parts[1]));
                            sqlCommand.Parameters.AddWithValue("@name", parts[2]);
                            sqlCommand.Parameters.AddWithValue("@catId", int.Parse(parts[3]));
                            sqlCommand.Parameters.AddWithValue("@price", decimal.Parse(parts[4]));
                            sqlCommand.Parameters.AddWithValue("@stock", int.Parse(parts[5]));
                            break;

                        case "delete":
                            sql = @"
                                BEGIN TRY
                                    BEGIN TRANSACTION;
                                    DELETE FROM [Order Details] WHERE ProductID = @id;
                                    DELETE FROM Products WHERE ProductID = @id;
                                    COMMIT TRANSACTION;
                                END TRY
                                BEGIN CATCH
                                    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                                    THROW;
                                END CATCH";
                            sqlCommand.Parameters.AddWithValue("@id", int.Parse(parts[1]));
                            break;

                        case "products":
                        default:
                            sql = "SELECT TOP 10 ProductID, ProductName, CategoryID, UnitPrice, UnitsInStock FROM Products ORDER BY ProductID DESC";
                            isQuery = true;
                            break;
                    }

                    sqlCommand.CommandText = sql;

                    if (isQuery)
                    {
                        using (var reader = sqlCommand.ExecuteReader())
                        {
                            response = FormatReader(reader);
                        }
                    }
                    else
                    {
                        int rows = sqlCommand.ExecuteNonQuery();
                        if (rows > 0)
                        {
                            switch (command)
                            {
                                case "add": response = "--- THÔNG BÁO: Thêm sản phẩm thành công! ---"; break;
                                case "update": response = "--- THÔNG BÁO: Cập nhật sản phẩm thành công! ---"; break;
                                case "delete": response = "--- THÔNG BÁO: Đã xóa sản phẩm thành công! ---"; break;
                                default: response = $"Thành công! Đã xử lý {rows} dòng."; break;
                            }
                        }
                        else
                        {
                            response = "--- CẢNH BÁO: Không có thay đổi nào được thực hiện (có thể ID không tồn tại). ---";
                        }
                    }
                }
            }
            catch (SqlException sqlEx)
            {
                response = $"Lỗi SQL: {sqlEx.Message}";
            }
            catch (Exception ex)
            {
                response = $"Lỗi xử lý: {ex.Message}";
            }

            byte[] responseBytes = Encoding.UTF8.GetBytes(response);
            stream.Write(responseBytes, 0, responseBytes.Length);
            Console.WriteLine("Đã gửi phản hồi cho client.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Lỗi: {ex.Message}");
        }
        finally
        {
            stream?.Close();
            client.Close();
        }
    }

    static string FormatReader(SqlDataReader reader)
    {
        var result = new StringBuilder();
        int fieldCount = reader.FieldCount;

        result.AppendLine(new string('=', 120));
        for (int i = 0; i < fieldCount; i++)
        {
            result.Append($"{reader.GetName(i),-25} | ");
        }
        result.AppendLine();
        result.AppendLine(new string('-', 120));

        while (reader.Read())
        {
            for (int i = 0; i < fieldCount; i++)
            {
                string value = reader[i]?.ToString() ?? "NULL";
                result.Append($"{value,-25} | ");
            }
            result.AppendLine();
        }
        result.AppendLine(new string('=', 120));
        return result.ToString();
    }

    static void StartServer(string host, int port)
    {
        TcpListener server = null;
        try
        {
            IPAddress localAddr = IPAddress.Parse(host);
            server = new TcpListener(localAddr, port);
            server.Start();
            Console.WriteLine($"SqlServer started at {host}:{port}. Waiting for client connections...");

            while (true)
            {
                TcpClient client = server.AcceptTcpClient();
                Console.WriteLine("Client connected.");
                Thread clientThread = new Thread(new ParameterizedThreadStart(ProcessClient));
                clientThread.Start(client);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Server error: {ex.Message}");
        }
        finally
        {
            server?.Stop();
        }
    }

    static void Main()
    {
        string host = "127.0.0.1";
        int port = 13002;
        StartServer(host, port);
    }
}
