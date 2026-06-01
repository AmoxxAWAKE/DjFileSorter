using DjFileSorter.Models;
using DjFileSorter.Services;
using DjFileSorter.Commands;
using Microsoft.WindowsAPICodePack.Dialogs;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.IO;
using System.Threading.Tasks;
using System.Windows;

namespace DjFileSorter.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged, ILogger, IProgressReporter
    {
        private string folderPath;
        private string logText;
        private int progressValue;
        private int progressMax;

        public string FolderPath
        {
            get => folderPath;
            set { folderPath = value; OnPropertyChanged(); }
        }

        public string LogText
        {
            get => logText;
            set { logText = value; OnPropertyChanged(); }
        }

        public int ProgressValue
        {
            get => progressValue;
            set { progressValue = value; OnPropertyChanged(); }
        }

        public int ProgressMax
        {
            get => progressMax;
            set { progressMax = value; OnPropertyChanged(); }
        }

        public RelayCommand BrowseCommand { get; }
        public RelayCommand SortCommand { get; }

        public MainViewModel()
        {
            BrowseCommand = new RelayCommand(_ => BrowseFolder());
            SortCommand = new RelayCommand(async _ => await SortFilesAsync(), _ => Directory.Exists(FolderPath));
        }

        private void BrowseFolder()
        {
            var dlg = new CommonOpenFileDialog { IsFolderPicker = true };
            if (dlg.ShowDialog() == CommonFileDialogResult.Ok)
                FolderPath = dlg.FileName;
        }

        private async Task SortFilesAsync()
        {
            LogText = "";
            ProgressValue = 0;

            var sorter = new FileSorter(
                FolderPath,
                new RegexFolderNameExtractor(),
                this,
                new SafeFileMover(),
                this);

            await Task.Run(() => sorter.Sort());

            MessageBox.Show("Sortierung abgeschlossen.");
        }

        public void Info(string message) => LogText += $"INFO: {message}\n";
        public void Error(string message) => LogText += $"ERROR: {message}\n";

        public void Report(SortProgress progress)
        {
            ProgressMax = progress.Total;
            ProgressValue = progress.Current;
            LogText += $"[{progress.Current}/{progress.Total}] {progress.FileName} → {progress.FolderName}\n";
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
