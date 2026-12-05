using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace ITGI.Core
{
    /// <summary>
    /// JSON file persistence utility rooted under Application.persistentDataPath/ITGI_Saves (or a custom directory).
    /// </summary>
    public static class SaveSystem
    {
        private const string DefaultRootFolder = "ITGI_Saves";

        public static string DefaultBaseDirectory => Path.Combine(Application.persistentDataPath, DefaultRootFolder);

        public static string ResolvePath(string relativePath, string baseDirectoryOverride = null)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                throw new ArgumentException("Relative path cannot be null or empty.", nameof(relativePath));
            }

            string baseDir = string.IsNullOrWhiteSpace(baseDirectoryOverride)
                ? DefaultBaseDirectory
                : baseDirectoryOverride;

            string sanitized = relativePath.TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return Path.Combine(baseDir, sanitized);
        }

        public static string SaveJson<T>(
            string relativePath,
            T data,
            bool prettyPrint = true,
            string baseDirectoryOverride = null)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            string json = JsonUtility.ToJson(data, prettyPrint);
            return SaveRawJson(relativePath, json, baseDirectoryOverride);
        }

        public static string SaveRawJson(
            string relativePath,
            string jsonContent,
            string baseDirectoryOverride = null)
        {
            string fullPath = ResolvePath(relativePath, baseDirectoryOverride);
            string directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(fullPath, jsonContent ?? string.Empty, Encoding.UTF8);
            return fullPath;
        }

        public static bool TryLoadJson<T>(
            string relativePath,
            out T data,
            string baseDirectoryOverride = null)
        {
            data = default;
            if (!TryLoadRawJson(relativePath, out string json, baseDirectoryOverride))
            {
                return false;
            }

            try
            {
                data = JsonUtility.FromJson<T>(json);
                return data != null;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Failed to deserialize '{relativePath}': {ex.Message}");
                data = default;
                return false;
            }
        }

        public static bool TryLoadRawJson(
            string relativePath,
            out string jsonContent,
            string baseDirectoryOverride = null)
        {
            jsonContent = null;
            string fullPath = ResolvePath(relativePath, baseDirectoryOverride);
            if (!File.Exists(fullPath))
            {
                return false;
            }

            try
            {
                jsonContent = File.ReadAllText(fullPath, Encoding.UTF8);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Failed to read '{fullPath}': {ex.Message}");
                return false;
            }
        }

        public static bool Exists(string relativePath, string baseDirectoryOverride = null)
        {
            string fullPath = ResolvePath(relativePath, baseDirectoryOverride);
            return File.Exists(fullPath);
        }

        public static bool Delete(string relativePath, string baseDirectoryOverride = null)
        {
            string fullPath = ResolvePath(relativePath, baseDirectoryOverride);
            if (!File.Exists(fullPath))
            {
                return false;
            }

            File.Delete(fullPath);
            return true;
        }

        public static string[] ListFiles(
            string subDirectory = "",
            string searchPattern = "*.json",
            string baseDirectoryOverride = null)
        {
            string baseDir = string.IsNullOrWhiteSpace(baseDirectoryOverride)
                ? DefaultBaseDirectory
                : baseDirectoryOverride;

            string targetDir = string.IsNullOrWhiteSpace(subDirectory)
                ? baseDir
                : Path.Combine(baseDir, subDirectory);

            if (!Directory.Exists(targetDir))
            {
                return Array.Empty<string>();
            }

            return Directory.GetFiles(targetDir, searchPattern, SearchOption.TopDirectoryOnly);
        }

        public static string SanitizeFileName(string rawName, string fallback = "blueprint")
        {
            if (string.IsNullOrWhiteSpace(rawName))
            {
                return fallback;
            }

            char[] invalid = Path.GetInvalidFileNameChars();
            StringBuilder sb = new StringBuilder(rawName.Length);
            for (int i = 0; i < rawName.Length; i++)
            {
                char c = rawName[i];
                bool isInvalid = false;
                for (int j = 0; j < invalid.Length; j++)
                {
                    if (c == invalid[j])
                    {
                        isInvalid = true;
                        break;
                    }
                }

                sb.Append(isInvalid ? '_' : c);
            }

            string result = sb.ToString().Trim();
            return string.IsNullOrEmpty(result) ? fallback : result;
        }
    }
}
