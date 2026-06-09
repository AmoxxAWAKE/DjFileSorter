using System;
using System.IO;

namespace DjFileSorter.Services
{
    public class EmptyFolderCleaner
    {
        private readonly string _basePath;
        private readonly ILogger _logger;

        public EmptyFolderCleaner(string basePath, ILogger logger)
        {
            _basePath = basePath;
            _logger = logger;
        }

        public void Cleanup()
        {
            if (!Directory.Exists(_basePath)) return;

            foreach (var dir in Directory.GetDirectories(_basePath, "*", SearchOption.AllDirectories))
            {
                try
                {
                    if (Directory.GetFiles(dir).Length == 0 &&
                        Directory.GetDirectories(dir).Length == 0)
                    {
                        Directory.Delete(dir);
                        _logger.Info($"Leerer Ordner gelöscht: {dir}");
                    }
                }
                catch (IOException ex)
                {
                    _logger.Error($"Fehler beim Löschen von {dir}: {ex.Message}");
                }
                catch (UnauthorizedAccessException ex)
                {
                    _logger.Error($"Zugriff verweigert beim Löschen von {dir}: {ex.Message}");
                }
            }
        }
    }
}


