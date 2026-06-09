using System;
using System.IO;

namespace DjFileSorter.Services
{
    public class PendingDeletionService
    {
        private readonly string _basePath;

        public PendingDeletionService(string basePath)
        {
            _basePath = basePath;
        }

        public void DeleteAll()
        {
            // Platzhalter: keine automatische Löschung ohne Bestätigung.
           
        }
    }
}
