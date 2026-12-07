using System;
using UnityEngine;

namespace MementoMori.Persistence
{
    /// <summary>
    /// Serializador puro en C# sobre UnityEngine.JsonUtility con validación y punto de migración.
    /// </summary>
    public static class SaveSerializer
    {
        public static string Serialize(SaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            data.Sanitize();
            return JsonUtility.ToJson(data, true);
        }

        public static bool TryDeserialize(string json, out SaveData data, out string error)
        {
            data = null;
            error = null;

            if (string.IsNullOrWhiteSpace(json))
            {
                error = "El contenido JSON está vacío o es nulo.";
                return false;
            }

            string trimmed = json.Trim();
            if (!trimmed.StartsWith("{", StringComparison.Ordinal) || !trimmed.EndsWith("}", StringComparison.Ordinal))
            {
                error = "El contenido no tiene estructura de objeto JSON válida.";
                return false;
            }

            try
            {
                data = JsonUtility.FromJson<SaveData>(trimmed);
            }
            catch (Exception ex)
            {
                error = $"Error al deserializar JSON: {ex.Message}";
                data = null;
                return false;
            }

            if (data == null)
            {
                error = "JsonUtility devolvió una instancia nula.";
                return false;
            }

            MigrateIfNeeded(data);
            data.Sanitize();
            return true;
        }

        private static void MigrateIfNeeded(SaveData data)
        {
            if (data.schemaVersion < SaveData.CurrentSchemaVersion)
            {
                // Punto de extensión para futuras migraciones de esquema.
                data.schemaVersion = SaveData.CurrentSchemaVersion;
            }
        }
    }
}
