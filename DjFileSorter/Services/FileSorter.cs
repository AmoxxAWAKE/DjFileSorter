
using DjFileSorter.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
namespace DjFileSorter.Services
{
 
    public class FileSorter : IFileSorter
    {
        private readonly string _basePath;
        private readonly IFolderNameExtractor _extractor;
        private readonly ILogger _logger;
        private readonly IFileMover _mover;
        private readonly IProgressReporter _progress;
        private readonly IDuplicateResolver _resolver;

        private int _totalFiles;
        private int _processedFiles;
        private int _sortedCount;
        private int _skippedCount;
        private int _errorCount;

       
        private readonly string _metaPath;
        private readonly Dictionary<string, FileItem> _meta = new();

        public FileSorter(
            string basePath,
            IFolderNameExtractor extractor,
            ILogger logger,
            IFileMover mover,
            IProgressReporter progress,
            IDuplicateResolver resolver)
        {
            _basePath = basePath ?? throw new ArgumentNullException(nameof(basePath));
            _extractor = extractor ?? throw new ArgumentNullException(nameof(extractor));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mover = mover ?? throw new ArgumentNullException(nameof(mover));
            _progress = progress ?? throw new ArgumentNullException(nameof(progress));
            _resolver = resolver ?? throw new ArgumentNullException(nameof(resolver));

            _metaPath = Path.Combine(_basePath, ".djfilesorter_meta.json");
            LoadMetaIfExists();
        }

        public async Task<SortResult> SortAsync()
        {
            if (!Directory.Exists(_basePath))
            {
                _logger.Error($"Basisordner existiert nicht: {_basePath}");
                return new SortResult { SortedCount = 0, SkippedCount = 0, ErrorCount = 0 };
            }

            var allFiles = Directory.GetFiles(_basePath, "*.*", SearchOption.AllDirectories)
                                                .Where(p => !IsInHiddenOrSystemFolder(p))
                                                .Where(p => !Path.GetFileName(p).Equals(".djfilesorter_meta.json", StringComparison.OrdinalIgnoreCase))
                                                .ToList();

            var detector = new DuplicateDetector(_logger, _basePath, _resolver);
            allFiles = detector.RemoveDuplicates(allFiles, out var duplicates);
            _progress.ReportDuplicates(duplicates);

            _totalFiles = allFiles.Count;
            _processedFiles = 0;
            _sortedCount = 0;
            _skippedCount = 0;
            _errorCount = 0;

            // Erzeuge FileItem-Liste (runtime meta)
            var items = allFiles.Select(p => GetOrCreateMetaItem(p)).ToList();

            foreach (var item in items)
            {
                // Laufzeit-Parallelisierung vermeiden, damit UI-Progress konsistent bleibt.
                await Task.Run(() => ProcessFile(item));
            }
            // Optional: leere Ordner aufräumen
            try { new EmptyFolderCleaner(_basePath, _logger).Cleanup(); } catch { }

            
            SaveMetaSafe();

            return new SortResult
            {
                SortedCount = _sortedCount,
                SkippedCount = _skippedCount,
                ErrorCount = _errorCount
            }
;
        }

        private bool IsInHiddenOrSystemFolder(string path)
        {
            try
            {
                var dir = new DirectoryInfo(Path.GetDirectoryName(path) ?? string.Empty);
                return dir.Attributes.HasFlag(FileAttributes.Hidden) || dir.Attributes.HasFlag(FileAttributes.System);
            }
            catch
            {
                return false;
            }
        }

        private FileItem GetOrCreateMetaItem(string path)
        {
            if (_meta.TryGetValue(path, out var existing)) return existing;
            var item = new FileItem(path);
            _meta[path] = item;
            return item;
        }

        private void ProcessFile(FileItem fileItem)
        {
            string fileName = fileItem.FileName;
            string folderName = _extractor.Extract(fileName) ?? "UNKNOWN";

            try
            {
                // Aktualisiere LastWriteTime falls nötig
                try { fileItem.LastWriteTimeUtc = File.GetLastWriteTimeUtc(fileItem.FullPath); } catch { }

                // Wenn bereits als sortiert markiert, überspringen
                if (fileItem.IsSorted)
                {
                    _logger.Info($"Überspringe bereits markierte Datei: {fileName}");
                    _skippedCount++;
                    _processedFiles++;
                    _progress.Report(new SortProgress { Current = _processedFiles, Total = _totalFiles, FileName = fileName, FolderName = folderName });
                    return;
                }

                var parentDir = Path.GetDirectoryName(fileItem.FullPath) ?? string.Empty;
                var currentFolderName = Path.GetFileName(parentDir) ?? string.Empty;

                // Nur verschieben, wenn Zielname ungleich aktuellem Ordnernamen ist
                if (string.Equals(folderName, currentFolderName, StringComparison.OrdinalIgnoreCase))
                {
                    _logger.Info($"Datei bereits im Zielordner '{currentFolderName}': {fileName}");
                    fileItem.IsSorted = true;
                    _skippedCount++;
                    _processedFiles++;
                    _progress.Report(new SortProgress { Current = _processedFiles, Total = _totalFiles, FileName = fileName, FolderName = folderName });
                    return;
                }

                string targetFolder = Path.Combine(_basePath, folderName);
                if (!Directory.Exists(targetFolder)) Directory.CreateDirectory(targetFolder);

                string targetFilePath = Path.Combine(targetFolder, fileName);
                int idx = 1;
                while (File.Exists(targetFilePath))
                {
                    targetFilePath = Path.Combine(targetFolder, Path.GetFileNameWithoutExtension(fileName) + $"_{idx}" + Path.GetExtension(fileName));
                    idx++;
                }

                // Verschieben über IFileMover (synchrones Move erwartet)
                _mover.Move(fileItem.FullPath, targetFilePath);

                // Meta aktualisieren: alter Pfad entfernen, neuer Pfad eintragen
                _meta.Remove(fileItem.FullPath);
                fileItem.FullPath = targetFilePath;
                fileItem.IsSorted = true;
                _meta[fileItem.FullPath] = fileItem;

                _sortedCount++;
                _processedFiles++;
                _progress.Report(new SortProgress { Current = _processedFiles, Total = _totalFiles, FileName = fileName, FolderName = folderName });
                _logger.Info($"Verschoben: {fileName} -> {folderName}");
            }
            catch (Exception ex)
            {
                _errorCount++;
                _processedFiles++;
                _progress.Report(new SortProgress { Current = _processedFiles, Total = _totalFiles, FileName = fileName, FolderName = folderName });
                _logger.Error($"Fehler beim Sortieren von {fileName}: {ex.Message}");
            }
        }

        #region Meta Persistence (optional, robust gegen Fehler)
        private void LoadMetaIfExists()
        {
            try
            {
                if (!File.Exists(_metaPath)) return;
                var json = File.ReadAllText(_metaPath);
                var list = JsonSerializer.Deserialize<List<FileItem>>(json) ?? new List<FileItem>();
                _meta.Clear();
                foreach (var it in list)
                {
                    if (!string.IsNullOrWhiteSpace(it.FullPath))
                        _meta[it.FullPath] = it;
                }
            }
            catch
            {
                // Meta-Load-Fehler ignorieren, Programm läuft weiter
            }
        }

        private void SaveMetaSafe()
        {
            try
            {
                var list = _meta.Values.ToList();
                var options = new JsonSerializerOptions { WriteIndented = true };
                File.WriteAllText(_metaPath, JsonSerializer.Serialize(list, options));
            }
            catch
            {
                // Meta-Save-Fehler ignorieren

            }
        #endregion
        }
    }
}

