using DjFileSorter.Commands;
using DjFileSorter.Core;
using DjFileSorter.Models;
using DjFileSorter.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Media;
using System.IO;
using System.Text.Json;

namespace DjFileSorter.ViewModels
{
    public class MainViewModel : ViewModelBase, ILogger, IProgressReporter
    {
        private string _folderPath = string.Empty;
        private string _logText = string.Empty;
        private string _duplicateLog = string.Empty;
        private int _progressValue = 0;
        private int _progressMax = 0;
        
        private List<string> _lastDetectedDuplicates = new List<string>();

        private readonly IFileSorterFactory _sorterFactory;
        private readonly IFolderNameExtractor _extractor;
        private readonly IFileMover _mover;
        private readonly ILogger _loggerService;

        private AsyncRelayCommand? _sortCmd;
        private AsyncRelayCommand? _deleteCmd;
        private AsyncRelayCommand? _restoreCmd;

        public ICommand SortCommand => _sortCmd!;
        private ICommand? _browseCommand;
        public ICommand BrowseCommand => _browseCommand ??= new RelayCommand(ExecuteBrowse);
        public ICommand DeleteDuplicatesCommand => _deleteCmd!;
        public ICommand RestoreBackupCommand => _restoreCmd!;

        private bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            set
            {
                if (SetProperty(ref _isBusy, value))
                {
                    _sortCmd?.RaiseCanExecuteChanged();
                    _deleteCmd?.RaiseCanExecuteChanged();
                    _restoreCmd?.RaiseCanExecuteChanged();
                    OnPropertyChanged(nameof(SortToolTip));
                    OnPropertyChanged(nameof(DeleteToolTip));
                    OnPropertyChanged(nameof(RestoreToolTip));
                }
            }
        }

        public string LogText { get => _logText; set => SetProperty(ref _logText, value); }

        public string DuplicateLog { get => _duplicateLog; set => SetProperty(ref _duplicateLog, value); }

        public int ProgressValue { get => _progressValue; set => SetProperty(ref _progressValue, value); }
        public int ProgressMax { get => _progressMax; set => SetProperty(ref _progressMax, value); }

        public MainViewModel()
        {
            // Fallback-Constructor für Designer/Tests
            _sorterFactory = new FileSorterFactory();
            _extractor = new RegexFolderNameExtractor();
            _mover = new SafeFileMover();
            _loggerService = this;

            _sortCmd = new AsyncRelayCommand(SortFilesAsync, () => !IsBusy && !string.IsNullOrWhiteSpace(FolderPath));
            _browseCommand = new RelayCommand(ExecuteBrowse);
            _deleteCmd = new AsyncRelayCommand(DeleteDuplicatesAsync, () => !IsBusy && (_lastDetectedDuplicates?.Count ?? 0) > 0);
            _restoreCmd = new AsyncRelayCommand(RestoreBackupAsync, () => !IsBusy && !string.IsNullOrWhiteSpace(FolderPath) && Directory.Exists(FolderPath) && Directory.GetDirectories(FolderPath, "DeletedBackup_*", SearchOption.TopDirectoryOnly).Length > 0);
        }

        public MainViewModel(IFileSorterFactory sorterFactory, IFolderNameExtractor extractor, IFileMover mover, ILogger logger)
            : this()
        {
            _sorterFactory = sorterFactory ?? throw new ArgumentNullException(nameof(sorterFactory));
            _extractor = extractor ?? throw new ArgumentNullException(nameof(extractor));
            _mover = mover ?? throw new ArgumentNullException(nameof(mover));
            _loggerService = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        private void BrowseFolder()
        {
            using var dlg = new System.Windows.Forms.FolderBrowserDialog();
            if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                FolderPath = dlg.SelectedPath;
            _sortCmd?.RaiseCanExecuteChanged();
            _restoreCmd?.RaiseCanExecuteChanged();
            OnPropertyChanged(nameof(SortToolTip));
            OnPropertyChanged(nameof(RestoreToolTip));
        }

        private void ExecuteBrowse()
        {
            void ShowDialogAction()
            {
                using (var dlg = new System.Windows.Forms.FolderBrowserDialog()
                {
                    Description = "Ordner zum Sortieren wählen",
                    ShowNewFolderButton = true
                })
                {
                    
                }
            }

            var app = System.Windows.Application.Current;
            if (app != null && !app.Dispatcher.CheckAccess())
            {
                // Ensure the dialog is shown on the UI (STA) thread
                app.Dispatcher.Invoke(ShowDialogAction);
            }
            else
            {
                ShowDialogAction();
            }
        }

        public string FolderPath
        {
            get => _folderPath;
            set
            {
                if (SetProperty(ref _folderPath, value))
                {
                    (SortCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
                    (RestoreBackupCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
                    (DeleteDuplicatesCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
                    OnPropertyChanged(nameof(SortToolTip));
                    OnPropertyChanged(nameof(RestoreToolTip));
                    OnPropertyChanged(nameof(DeleteToolTip));
                }
            }
        }

        private async Task SortFilesAsync()
        {
            try
            {
                // Reset logs and progress
                LogText = string.Empty;
                DuplicateLog = string.Empty;
                ProgressValue = 0;
                ProgressMax = 0;

                if (string.IsNullOrWhiteSpace(FolderPath))
                {
                    Error("Kein Ordnerpfad angegeben.");
                    return;
                }
              
                var sorter = _sorterFactory.Create(FolderPath, _extractor, this, _mover, this);
                
                   Info($"Starte Sortieren für: {FolderPath}");
                    await sorter.SortAsync();
                    Info("Sortieren abgeschlossen.");
               bool _isSorted = true;
                
            

                // Progress zurücksetzen und Info-Box anzeigen
                ProgressValue = 0;
                ProgressMax = 0;
                SystemSounds.Asterisk.Play();
                MessageBox.Show("Sortieren abgeschlossen.", "Fertig", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                Error($"Fehler beim Sortieren: {ex.Message}");
            }
        }

        private async Task DeleteDuplicatesAsync()
        {
            if (_lastDetectedDuplicates == null || _lastDetectedDuplicates.Count == 0)
            {
                MessageBox.Show("Keine Duplikate zum Löschen vorhanden.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var confirm = MessageBox.Show($"Soll {_lastDetectedDuplicates.Count} Duplikate in ein Backup verschoben werden?", "Bestätigen", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.Yes) return;

            string backupDir = Path.Combine(FolderPath, "DeletedBackup_" + DateTime.Now.ToString("f"));

           
            try {
                Directory.CreateDirectory(backupDir);
            }
            catch
            {
                backupDir = Path.Combine(Path.GetTempPath(), "DeletedBackup_" + DateTime.Now.ToString("f"));
                    Directory.CreateDirectory(backupDir);
            }
   
            // Find tmp files before starting heavy IO to allow user prompt on UI thread
            var tmpFiles = new List<string>();
            try
            {
                if (!string.IsNullOrWhiteSpace(FolderPath) && Directory.Exists(FolderPath))
                    tmpFiles.AddRange(Directory.GetFiles(FolderPath, "*.tmp", SearchOption.AllDirectories));
            }
            catch { }

            bool includeTmp = false;
            if (tmpFiles.Count > 0)
            {
                var res = MessageBox.Show($"Es wurden {tmpFiles.Count} zu Sicherung temporäre Dateien erzeugt. Sollen diese ebenfalls ins Backup verschoben werden?", "TMP Dateien", MessageBoxButton.YesNo, MessageBoxImage.Question);
                includeTmp = (res == MessageBoxResult.Yes);
            }

            IsBusy = true;
            var manifest = new List<BackupManifestEntry>();
            int moved = 0;

            await Task.Run(() =>
            {
                foreach (var f in _lastDetectedDuplicates)
                {
                    try
                    {
                        if (File.Exists(f))
                        {
                            string target = Path.Combine(backupDir, Path.GetFileName(f));
                            int idx = 1;
                            while (File.Exists(target))
                            {
                                target = Path.Combine(backupDir, Path.GetFileNameWithoutExtension(f) + $"_{idx}" + Path.GetExtension(f));
                                idx++;
                            }
                            File.Move(f, target);
                            manifest.Add(new BackupManifestEntry(f, target));
                            moved++;
                        }
                    }
                    catch (Exception ex)
                    {
                        // Log thread-safe into logger service
                        _loggerService.Error($"Fehler beim Verschieben von {f}: {ex.Message}");
                    }
                }

                if (includeTmp)
                {
                    int tMoved = 0;
                    foreach (var t in tmpFiles)
                    {
                        try
                        {
                            if (!File.Exists(t)) continue;
                            string ttarget = Path.Combine(backupDir, Path.GetFileName(t));
                            int idx = 1;
                            while (File.Exists(ttarget))
                            {
                                ttarget = Path.Combine(backupDir, Path.GetFileNameWithoutExtension(t) + $"_" + Path.GetExtension(t));
                                idx++;
                            }
                            File.Move(t, ttarget);
                            manifest.Add(new BackupManifestEntry(t, ttarget));
                            tMoved++;
                        }
                        catch (Exception ex) { _loggerService.Error($"Fehler beim Verschieben von tmp {t}: {ex.Message}"); }
                    }
                    // include tMoved in moved count for summary
                    moved += tMoved;
                }

                // Write manifest
                try
                {
                    var manifestPath = Path.Combine(backupDir, "backup_manifest.json");
                    var options = new JsonSerializerOptions { WriteIndented = true };
                    var json = JsonSerializer.Serialize(manifest, options);
                    File.WriteAllText(manifestPath, json);
                }
                catch { }
            });

            IsBusy = false;

            Info($"Duplikate in Backup verschoben: {moved}");
            _lastDetectedDuplicates.Clear();
            DuplicateLog = string.Empty;
        }

        private async Task RestoreBackupAsync()
        {
            if (string.IsNullOrWhiteSpace(FolderPath) || !Directory.Exists(FolderPath))
            {
                MessageBox.Show("Kein gültiger Ordnerpfad für Wiederherstellung.", "Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var backups = Directory.GetDirectories(FolderPath, "DeletedBackup_*", SearchOption.TopDirectoryOnly);
            if (backups.Length == 0)
            {
                MessageBox.Show("Kein Backup gefunden.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var latest = backups.OrderByDescending(d => d).First();
            var confirm = MessageBox.Show($"Backup '{Path.GetFileName(latest)}' wiederherstellen?", "Wiederherstellen", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            IsBusy = true;
            int restored = 0;

            await Task.Run(() =>
            {
                var manifestPath = Path.Combine(latest, "backup_manifest.json");
                if (File.Exists(manifestPath))
                {
                    try
                    {
                        var json = File.ReadAllText(manifestPath);
                        var entries = JsonSerializer.Deserialize<List<BackupManifestEntry>>(json) ?? new List<BackupManifestEntry>();
                        foreach (var e in entries)
                        {
                            try
                            {
                                string target = e.OriginalPath;
                                var targetDir = Path.GetDirectoryName(target) ?? FolderPath;
                                if (!Directory.Exists(targetDir)) Directory.CreateDirectory(targetDir);
                                int idx = 1;
                                while (File.Exists(target))
                                {
                                    target = Path.Combine(targetDir, Path.GetFileNameWithoutExtension(target) + $"_restored_{idx}" + Path.GetExtension(target));
                                    idx++;
                                }
                                File.Move(e.BackupPath, target);
                                restored++;
                            }
                            catch (Exception ex)
                            {
                                _loggerService.Error($"Fehler beim Wiederherstellen von {e.BackupPath}: {ex.Message}");
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _loggerService.Error($"Fehler beim Lesen des Manifests: {ex.Message}");
                    }
                }
                else
                {
                    foreach (var f in Directory.GetFiles(latest))
                    {
                        try
                        {
                            string target = Path.Combine(FolderPath, Path.GetFileName(f));
                            int idx = 1;
                            while (File.Exists(target))
                            {
                                target = Path.Combine(FolderPath, Path.GetFileNameWithoutExtension(f) + $"_restored_{idx}" + Path.GetExtension(f));
                                idx++;
                            }
                            File.Move(f, target);
                            restored++;
                        }
                        catch (Exception ex)
                        {
                            _loggerService.Error($"Fehler beim Wiederherstellen von {f}: {ex.Message}");
                        }
                    }
                }
            });

            IsBusy = false;

            var del = MessageBox.Show($"{restored} Dateien wiederhergestellt. Backup-Ordner löschen?", "Aufräumen", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (del == MessageBoxResult.Yes)
            {
                try { Directory.Delete(latest, true); } catch { }
            }
        }

        public void Info(string msg) => LogText += msg + Environment.NewLine;
        public void Error(string msg) => LogText += "ERROR: " + msg + Environment.NewLine;


        public string SortToolTip
            => IsBusy ? "Bitte warten — ein Vorgang läuft." : string.IsNullOrWhiteSpace(FolderPath) ? "Bitte wähle zuerst einen Ordner zum Sortieren aus." : string.Empty;

        public string DeleteToolTip
            => IsBusy ? "Bitte warten — ein Vorgang läuft." : (_lastDetectedDuplicates == null || _lastDetectedDuplicates.Count == 0) ? "Keine Duplikate zum Löschen vorhanden." : string.Empty;

        public string RestoreToolTip
            => IsBusy ? "Bitte warten — ein Vorgang läuft." : (string.IsNullOrWhiteSpace(FolderPath) || !Directory.Exists(FolderPath) || Directory.GetDirectories(FolderPath, "DeletedBackup_*", SearchOption.TopDirectoryOnly).Length == 0) ? "Kein Backup im ausgewählten Ordner vorhanden." : string.Empty;

        public void Report(SortProgress p)
        {
            ProgressMax = p.Total;
            ProgressValue = p.Current;
        }

        public void ReportDuplicates(IEnumerable<string> duplicates)
        {
            var list = duplicates?.ToList() ?? new List<string>();
            _lastDetectedDuplicates = list;
            DuplicateLog = string.Join(Environment.NewLine, list);
            _deleteCmd?.RaiseCanExecuteChanged();
        }

        private void RestoreBackup()
        {
            if (string.IsNullOrWhiteSpace(FolderPath) || !Directory.Exists(FolderPath))
            {
                MessageBox.Show("Kein gültiger Ordnerpfad für Wiederherstellung.", "Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var backups = Directory.GetDirectories(FolderPath, "DeletedBackup_*", SearchOption.TopDirectoryOnly);
            if (backups.Length == 0)
            {
                MessageBox.Show("Kein Backup gefunden.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var latest = backups.OrderByDescending(d => d).First();
            var confirm = MessageBox.Show($"Backup '{Path.GetFileName(latest)}' wiederherstellen?", "Wiederherstellen", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            int restored = 0;
            foreach (var f in Directory.GetFiles(latest))
            {
                try
                {
                    string target = Path.Combine(FolderPath, Path.GetFileName(f));
                    int idx = 1;
                    while (File.Exists(target))
                    {
                        target = Path.Combine(FolderPath, Path.GetFileNameWithoutExtension(f) + $"_restored_{idx}" + Path.GetExtension(f));
                        idx++;
                    }
                    File.Move(f, target);
                    restored++;
                }
                catch (Exception ex)
                {
                    Error($"Fehler beim Wiederherstellen von {f}: {ex.Message}");
                }
            }

            var del = MessageBox.Show($"{restored} Dateien wiederhergestellt. Backup-Ordner löschen?", "Aufräumen", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (del == MessageBoxResult.Yes)
            {
                try { Directory.Delete(latest, true); } catch { }
            }
        }

        // Manifest entry for backups: original -> backup path
        internal record BackupManifestEntry(string OriginalPath, string BackupPath);
    }
}
