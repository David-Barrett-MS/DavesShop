using System.Text;

namespace DavesShopAPI.xUnit.Tests.Utils
{
    public class TestLogger
    {
        private readonly string? _logFilePath;
        private readonly StringBuilder _logBuffer = new StringBuilder();
        private readonly object _lockObject = new object();

        public TestLogger(string? logFilePath = null)
        {
            _logFilePath = logFilePath;
            if (!string.IsNullOrEmpty(_logFilePath))
            {
                var directory = Path.GetDirectoryName(_logFilePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }
            }
        }

        public void Log(string message, string level = "INFO")
        {
            lock (_lockObject)
            {
                var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                var formattedMessage = $"[{timestamp}] [{level}] {message}";
                
                Console.WriteLine(formattedMessage);
                _logBuffer.AppendLine(formattedMessage);
            }
        }

        public void LogSuccess(string message)
        {
            Log($"✓ {message}", "SUCCESS");
        }

        public void LogError(string message)
        {
            Log($"✗ {message}", "ERROR");
        }

        public void LogWarning(string message)
        {
            Log($"⚠ {message}", "WARNING");
        }

        public void LogSection(string sectionName)
        {
            var separator = new string('=', 80);
            Log(separator);
            Log($"  {sectionName}");
            Log(separator);
        }

        public void LogSubSection(string subSectionName)
        {
            var separator = new string('-', 80);
            Log(separator);
            Log($"  {subSectionName}");
            Log(separator);
        }

        public void Flush()
        {
            lock (_lockObject)
            {
                if (!string.IsNullOrEmpty(_logFilePath))
                {
                    File.WriteAllText(_logFilePath, _logBuffer.ToString());
                    Log($"Log file saved to: {_logFilePath}");
                }
            }
        }

        public string GetLogContent()
        {
            lock (_lockObject)
            {
                return _logBuffer.ToString();
            }
        }
    }
}
