using System;
using System.IO;
using DjFileSorter.Models;
using DjFileSorter.Services;

namespace DjFileSorter.Services
{
    public class FileSorter
    {
        private readonly string basePath;
        private readonly IFolderNameExtractor extractor;
        private readonly ILogger logger;
        private readonly IFileMover mover;
        private readonly IProgressReporter progress;

        public FileSorter(
            string filePath,
            IFolderNameExtractor extractor,
            ILogger logger,
            IFileMover mover,
            IProgressReporter progress)
        {
            this.basePath = filePath;
            this.extractor = extractor;
            this.logger = logger;
            this.mover = mover;
            this.progress = progress;
        }

        public void Sort()
        {
            var files = Directory.GetFiles(basePath);
            int total = files.Length;
            int current = 0;

            foreach (var fullFilePath in files)
            {
                string fileName = Path.GetFileName(fullFilePath);
                string folderName = extractor.Extract(fileName);
                string targetFolder = Path.Combine(basePath, folderName);
                string targetFilePath = Path.Combine(targetFolder, fileName);

                try
                {
                    if (!Directory.Exists(targetFolder))
                        Directory.CreateDirectory(targetFolder);

                    mover.Move(fullFilePath, targetFilePath);

                    logger.Info($"Verschoben: {fileName} → {folderName}");

                    current++;

                    progress.Report(new SortProgress
                    {
                        Current = current,
                        Total = total,
                        FileName = fileName,
                        FolderName = folderName
                    });
                }
                catch (Exception ex)
                {
                    logger.Error($"Fehler bei {fileName}: {ex.Message}");
                }
            }

            new EmptyFolderCleaner(basePath, logger).Cleanup();
        }
    }
}
