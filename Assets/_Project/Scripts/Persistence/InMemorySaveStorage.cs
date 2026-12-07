using System;
using System.Collections.Generic;

namespace MementoMori.Persistence
{
    /// <summary>
    /// Implementación determinista en memoria de ISaveStorage para pruebas unitarias rápidas.
    /// </summary>
    public class InMemorySaveStorage : ISaveStorage
    {
        private readonly Dictionary<string, string> slots = new Dictionary<string, string>(StringComparer.Ordinal);

        public bool Exists(string slotKey)
        {
            return !string.IsNullOrWhiteSpace(slotKey) && slots.ContainsKey(slotKey);
        }

        public string Read(string slotKey)
        {
            if (string.IsNullOrWhiteSpace(slotKey)) return null;
            return slots.TryGetValue(slotKey, out string payload) ? payload : null;
        }

        public void Write(string slotKey, string payload)
        {
            if (string.IsNullOrWhiteSpace(slotKey))
            {
                throw new ArgumentException("El identificador de slot no puede estar vacío.", nameof(slotKey));
            }
            if (string.IsNullOrWhiteSpace(payload))
            {
                throw new ArgumentException("El contenido de guardado no puede estar vacío.", nameof(payload));
            }
            slots[slotKey] = payload;
        }

        public void Delete(string slotKey)
        {
            if (!string.IsNullOrWhiteSpace(slotKey))
            {
                slots.Remove(slotKey);
            }
        }

        public void Clear()
        {
            slots.Clear();
        }
    }
}
