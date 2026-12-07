using System;
using System.IO;
using System.Text;

namespace MementoMori.Persistence
{
    /// <summary>
    /// Almacenamiento en disco con escritura atómica (.tmp -> .bak -> .json) y soporte de respaldo.
    /// </summary>
    public class JsonFileSaveStorage : ISaveStorage, IBackupSaveStorage
    {
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);
        private readonly string baseDirectory;

        public string BaseDirectory => baseDirectory;

        public JsonFileSaveStorage(string baseDirectory)
        {
            if (string.IsNullOrWhiteSpace(baseDirectory))
            {
                throw new ArgumentException("El directorio base de guardado no puede estar vacío.", nameof(baseDirectory));
            }
            this.baseDirectory = baseDirectory;
        }

        public bool Exists(string slotKey)
        {
            string primaryPath = GetPrimaryPath(slotKey);
            string backupPath = GetBackupPath(slotKey);
            return File.Exists(primaryPath) || File.Exists(backupPath);
        }

        public string Read(string slotKey)
        {
            string primaryPath = GetPrimaryPath(slotKey);
            if (File.Exists(primaryPath))
            {
                try
                {
                    string content = File.ReadAllText(primaryPath, Utf8NoBom);
                    if (!string.IsNullOrWhiteSpace(content))
                    {
                        return content;
                    }
                }
                catch (IOException)
                {
                    // Intentar respaldo si el archivo principal no se pudo leer
                }
                catch (UnauthorizedAccessException)
                {
                    // Intentar respaldo si el archivo principal está bloqueado
                }
            }

            if (TryReadBackup(slotKey, out string backupContent))
            {
                return backupContent;
            }

            return null;
        }

        public bool TryReadBackup(string slotKey, out string payload)
        {
            payload = null;
            string backupPath = GetBackupPath(slotKey);
            if (!File.Exists(backupPath))
            {
                return false;
            }

            try
            {
                string content = File.ReadAllText(backupPath, Utf8NoBom);
                if (string.IsNullOrWhiteSpace(content))
                {
                    return false;
                }
                payload = content;
                return true;
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }

        public void Write(string slotKey, string payload)
        {
            if (string.IsNullOrWhiteSpace(payload))
            {
                throw new ArgumentException("El contenido de guardado no puede estar vacío.", nameof(payload));
            }

            Directory.CreateDirectory(baseDirectory);

            string primaryPath = GetPrimaryPath(slotKey);
            string tempPath = GetTempPath(slotKey);
            string backupPath = GetBackupPath(slotKey);

            File.WriteAllText(tempPath, payload, Utf8NoBom);

            var tempInfo = new FileInfo(tempPath);
            if (!tempInfo.Exists || tempInfo.Length == 0)
            {
                throw new IOException($"La escritura temporal falló o quedó vacía: {tempPath}");
            }

            if (File.Exists(primaryPath))
            {
                File.Copy(primaryPath, backupPath, true);
                File.Copy(tempPath, primaryPath, true);
                File.Delete(tempPath);
            }
            else
            {
                File.Move(tempPath, primaryPath);
            }
        }

        public void Delete(string slotKey)
        {
            DeleteIfExists(GetPrimaryPath(slotKey));
            DeleteIfExists(GetTempPath(slotKey));
            DeleteIfExists(GetBackupPath(slotKey));
        }

        public string GetPrimaryPath(string slotKey) => Path.Combine(baseDirectory, $"{SanitizeSlotKey(slotKey)}.json");
        public string GetTempPath(string slotKey) => Path.Combine(baseDirectory, $"{SanitizeSlotKey(slotKey)}.json.tmp");
        public string GetBackupPath(string slotKey) => Path.Combine(baseDirectory, $"{SanitizeSlotKey(slotKey)}.json.bak");

        private static string SanitizeSlotKey(string slotKey)
        {
            if (string.IsNullOrWhiteSpace(slotKey))
            {
                throw new ArgumentException("El identificador de slot no puede estar vacío.", nameof(slotKey));
            }

            char[] invalidChars = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder(slotKey.Length);
            foreach (char c in slotKey.Trim())
            {
                if (Array.IndexOf(invalidChars, c) >= 0 || c == '.' || c == '/' || c == '\\')
                {
                    sb.Append('_');
                }
                else
                {
                    sb.Append(c);
                }
            }
            string sanitized = sb.ToString();
            if (sanitized.Length > 64)
            {
                sanitized = sanitized.Substring(0, 64);
            }

            if (IsReservedWindowsName(sanitized))
            {
                sanitized = "slot_" + sanitized;
            }

            return sanitized;
        }

        private static bool IsReservedWindowsName(string name)
        {
            switch (name.ToUpperInvariant())
            {
                case "CON":
                case "PRN":
                case "AUX":
                case "NUL":
                case "COM1": case "COM2": case "COM3": case "COM4": case "COM5":
                case "COM6": case "COM7": case "COM8": case "COM9":
                case "LPT1": case "LPT2": case "LPT3": case "LPT4": case "LPT5":
                case "LPT6": case "LPT7": case "LPT8": case "LPT9":
                    return true;
                default:
                    return false;
            }
        }

        private static void DeleteIfExists(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
