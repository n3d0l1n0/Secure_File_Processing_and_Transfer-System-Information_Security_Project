using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace ZastitaAPI.Services
{
    public class LogService
    {
        private readonly string _logFilePath;
        private readonly object _lockObject = new object();

        public LogService(string logDirectory = "Logs")
        {
            if (!Directory.Exists(logDirectory))
                Directory.CreateDirectory(logDirectory);

            _logFilePath = Path.Combine(logDirectory, $"log_{DateTime.Now:yyyyMMdd}.json");
            
            Console.WriteLine($"[LogService] Logovanje: {Path.GetFullPath(_logFilePath)}");
        }

        public void Log(string category, string action, string details)
        {
            var logEntry = new
            {
                Timestamp = DateTime.UtcNow,
                Category = category,
                Action = action,
                Details = details
            };

            lock (_lockObject)
            {
                try
                {
                    string json = JsonSerializer.Serialize(logEntry, new JsonSerializerOptions { WriteIndented = false });
                    File.AppendAllText(_logFilePath, json + Environment.NewLine);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[LogService] Neuspešno logovanje: {ex.Message}");
                }
            }
        }

        public List<Dictionary<string, JsonElement>> GetLogs()
        {
            var logs = new List<Dictionary<string, JsonElement>>();

            if (!File.Exists(_logFilePath))
                return logs;

            lock (_lockObject)
            {
                try
                {
                    string[] lines = File.ReadAllLines(_logFilePath);
                    foreach (string line in lines)
                    {
                        if (string.IsNullOrWhiteSpace(line)) continue;

                        try
                        {
                            var log = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(line);
                            if (log != null)
                                logs.Add(log);
                        }
                        catch
                        {
                            
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[LogService] Neuspešno čitanje logova: {ex.Message}");
                }
            }

            return logs;
        }
    }
}
