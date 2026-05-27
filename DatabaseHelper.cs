using System;
using System.Data.SQLite;
using System.IO;

namespace IndustrialMonitorV2
{
    public static class DatabaseHelper
    {
        private static readonly string DbFilePath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "IndustrialMonitor.db");

        private static readonly string ConnectionString = $"Data Source={DbFilePath};Version=3;";

        public static void Initialize()
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();
                    string sql = @"CREATE TABLE IF NOT EXISTS TemperatureLog (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Value REAL NOT NULL,
                        Timestamp DATETIME DEFAULT CURRENT_TIMESTAMP
                    );";
                    using (var command = new SQLiteCommand(sql, connection))
                    {
                        command.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                // 如果初始化失败，把错误信息写入日志文件
                File.WriteAllText(
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "db_error.log"),
                    ex.ToString());
            }
            CreateLogTable();
        }
        public static void Log(string message)
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();
                    string sql = "INSERT INTO OperationLog (Message, Timestamp) VALUES (@Message, @Timestamp);";
                    using (var command = new SQLiteCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@Message", message);
                        command.Parameters.AddWithValue("@Timestamp", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                        command.ExecuteNonQuery();
                    }
                }
            }
            catch { }
        }
        public static void CreateLogTable()
        {
            using (var connection = new SQLiteConnection(ConnectionString))
            {
                connection.Open();
                string sql = @"CREATE TABLE IF NOT EXISTS OperationLog (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            Message TEXT NOT NULL,
            Timestamp DATETIME DEFAULT CURRENT_TIMESTAMP
        );";
                using (var command = new SQLiteCommand(sql, connection))
                {
                    command.ExecuteNonQuery();
                }
            }
        }

        public static void InsertTemperature(double value)
        {
            try
            {
                using (var connection = new SQLiteConnection(ConnectionString))
                {
                    connection.Open();
                    string sql = "INSERT INTO TemperatureLog (Value, Timestamp) VALUES (@Value, @Timestamp);";
                    using (var command = new SQLiteCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@Value", value);
                        command.Parameters.AddWithValue("@Timestamp", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                        command.ExecuteNonQuery();
                    }
                }
            }
            catch
            {
                // 静默失败，不影响主程序运行
            }
        }
    }
}