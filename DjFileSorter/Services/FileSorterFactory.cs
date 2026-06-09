using System;

namespace DjFileSorter.Services
{
    public class FileSorterFactory : IFileSorterFactory
    {
        public IFileSorter Create( string basePath, IFolderNameExtractor extractor, ILogger logger, IFileMover mover, IProgressReporter progress)
        {
            return new FileSorter( basePath, extractor, logger, mover, progress, new DefaultDuplicateResolver());
        }
    }
}
