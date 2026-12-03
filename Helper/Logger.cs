namespace IOMotion.Helper
{
    public static class Logger
    {
        private static readonly string LogDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
        private static readonly string LogFilePath;
        private static readonly object LockObj = new object();

        static Logger()
        {
            // Tạo thư mục Logs nếu chưa có
            if (!Directory.Exists(LogDirectory))
                Directory.CreateDirectory(LogDirectory);

            // Tên file log theo ngày (ví dụ: log_2026-07-24.txt)
            string date = DateTime.Now.ToString("yyyy-MM-dd");
            LogFilePath = Path.Combine(LogDirectory, $"log_{date}.txt");
        }

        public static void Log(string message)
        {
            string logEntry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [INFO] {message}";
            WriteToFile(logEntry);
        }

        public static void LogError(string message)
        {
            string logEntry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [ERROR] {message}";
            WriteToFile(logEntry);
        }

        private static void WriteToFile(string logEntry)
        {
            lock (LockObj)
            {
                try
                {
                    File.AppendAllText(LogFilePath, logEntry + Environment.NewLine);
                }
                catch (Exception ex)
                {
                    // Nếu không ghi được file, ít nhất in ra console để báo lỗi
                    Console.WriteLine($"⚠️ Không thể ghi log: {ex.Message}");
                }
            }
        }
    }
}
