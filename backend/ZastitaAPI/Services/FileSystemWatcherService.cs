using System;
using System.IO;
using System.Threading;
using ZastitaAPI.Models;      
using ZastitaAPI.Algorithms; 
using ZastitaAPI.Services;  

namespace ZastitaAPI.Services
{
    public class FileSystemWatcherService : IDisposable
    {
        private FileSystemWatcher? _watcher;
        private readonly CryptoService _cryptoService;
        private readonly LogService _logService;

        private string _outputDirectory = "X";
        private byte[]? _currentKey;
        private string _currentAlgorithm = "XTEA-OFB";

        public event EventHandler<FileDetectedEventArgs>? FileDetected;

        public FileSystemWatcherService(CryptoService cryptoService, LogService logService)
        {
            _cryptoService = cryptoService;
            _logService = logService;
        }

        public void Start(string targetDirectory, string outputDirectory, byte[] key, string algorithm)
        {
            if (string.IsNullOrWhiteSpace(targetDirectory))
                throw new ArgumentException("Target folder ne sme da bude prazan.", nameof(targetDirectory));

            if (string.IsNullOrWhiteSpace(outputDirectory))
                throw new ArgumentException("Output folder ne sme da bude prazan.", nameof(outputDirectory));

            if (key == null || key.Length == 0)
                throw new ArgumentException("Ključ ne sme da bude prazan.", nameof(key));

            _outputDirectory = outputDirectory;
            _currentKey = key;
            _currentAlgorithm = algorithm;

            if (!Directory.Exists(targetDirectory))
                Directory.CreateDirectory(targetDirectory);

            if (!Directory.Exists(outputDirectory))
                Directory.CreateDirectory(outputDirectory);

            _watcher = new FileSystemWatcher(targetDirectory)
            {
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.CreationTime,
                Filter = "*.*",
                IncludeSubdirectories = false,
                EnableRaisingEvents = true
            };

            _watcher.Created += OnFileCreated;

            _logService.Log("FileSystemWatcher", "Pokrenuto", $"Posmatramo: {targetDirectory}, Output: {outputDirectory}, Algoritam: {_currentAlgorithm}");
        }

        public void Stop()
        {
            if (_watcher != null)
            {
                _watcher.EnableRaisingEvents = false;
                _watcher.Created -= OnFileCreated;
                _watcher.Dispose();
                _watcher = null;
                _logService.Log("FileSystemWatcher", "Zaustavljeno", "FSW zaustavljeno");
            }
        }

        private void OnFileCreated(object sender, FileSystemEventArgs e)
        {
            try
            {
                Thread.Sleep(1000);

                string fullPath = e.FullPath;
                string fileName = e.Name ?? Path.GetFileName(fullPath);

                _logService.Log("FileSystemWatcher", "FileDetected", $"Fajl detektovan: {fullPath}");
                FileDetected?.Invoke(this, new FileDetectedEventArgs
                {
                    FilePath = fullPath,
                    FileName = fileName
                });

                if (_currentKey == null)
                {
                    _logService.Log("FileSystemWatcher", "NoKey", "Ključ je null, preskačemo auto-encrypt.");
                    return;
                }

                byte[] fileData = File.ReadAllBytes(fullPath);

                byte[] encrypted = _cryptoService.EncryptFile(fileData, fileName, _currentAlgorithm, _currentKey, out var metadata);

                if (!Directory.Exists(_outputDirectory))
                    Directory.CreateDirectory(_outputDirectory);

                string encryptedName = $"{fileName}.encrypted";
                string outputPath = Path.Combine(_outputDirectory, encryptedName);

                File.WriteAllBytes(outputPath, encrypted);

                _logService.Log("FileSystemWatcher", "AutomatskiEncrypt", $"Input: {fullPath}, Output: {outputPath}, Algoritam: {_currentAlgorithm}");
            }
            catch (Exception ex)
            {
                _logService.Log("FileSystemWatcher", "Greška", ex.ToString());
            }
        }

        public void Dispose()
        {
            Stop();
        }
    }

    public class FileDetectedEventArgs : EventArgs
    {
        public string FilePath { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
    }
}