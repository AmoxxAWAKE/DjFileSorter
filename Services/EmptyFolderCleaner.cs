using System.IO;

namespace DjFileSorter.Services
{
    public class EmptyFolderCleaner
    {
        private readonly string basePath;
        private readonly ILogger logger;

        public EmptyFolderCleaner(string basePath, ILogger logger)
        {
            this.basePath = basePath;
            this.logger = logger;
        }

        public void Cleanup()
        {
            foreach (var dir in Directory.GetDirectories(basePath))
            {
                if (Directory.GetFiles(dir).Length == 0 &&
                    Directory.GetDirectories(dir).Length == 0)
                {
                    Directory.Delete(dir);
                    logger.Info($"Leerer Ordner gelöscht: {dir}");
                }
            }
        }
    }
}
