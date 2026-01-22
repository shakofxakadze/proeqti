using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace ATMConsoleApp.Services
{
    public interface IFileService
    {
        void EnsureFileExists(string filePath, string defaultJson = "[]");
        List<T> LoadList<T>(string filePath);
        bool SaveList<T>(string filePath, List<T> data);
        bool DeleteFile(string filePath);
    }

    public class JsonFileService : IFileService
    {
        private readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true
        };

        public void EnsureFileExists(string filePath, string defaultJson = "[]")
        {
            string? dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrWhiteSpace(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            if (!File.Exists(filePath))
            {
                File.WriteAllText(filePath, defaultJson);
            }
        }

        public List<T> LoadList<T>(string filePath)
        {
            try
            {
                EnsureFileExists(filePath);

                string json = File.ReadAllText(filePath);
                var data = JsonSerializer.Deserialize<List<T>>(json, _jsonOptions);

                return data ?? new List<T>();
            }
            catch
            {
                return new List<T>();
            }
        }

        public bool SaveList<T>(string filePath, List<T> data)
        {
            try
            {
                EnsureFileExists(filePath);

                string json = JsonSerializer.Serialize(data, _jsonOptions);
                File.WriteAllText(filePath, json);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public bool DeleteFile(string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
