namespace MementoMori.Persistence
{
    /// <summary>
    /// Abstracción de almacenamiento para desacoplar la persistencia del sistema de archivos real.
    /// </summary>
    public interface ISaveStorage
    {
        bool Exists(string slotKey);
        string Read(string slotKey);
        void Write(string slotKey, string payload);
        void Delete(string slotKey);
    }

    /// <summary>
    /// Extensión opcional para storages que mantienen respaldo ante corrupción del archivo principal.
    /// </summary>
    public interface IBackupSaveStorage
    {
        bool TryReadBackup(string slotKey, out string payload);
    }
}
