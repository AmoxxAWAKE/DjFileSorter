using DjFileSorter.Models;
using System;
using System.IO;

namespace DjFileSorter.Models
{
    public class FileItem
    {
        public string FullPath { get; set; } = string.Empty;
        public string FileName => Path.GetFileName(FullPath) ?? string.Empty;
        public bool IsSorted { get; set; } = false;
        public DateTime LastWriteTimeUtc { get; set; } = DateTime.MinValue;

       public FileItem() { }
        public FileItem(string path)
       {
            FullPath = path ?? string.Empty;
          try { LastWriteTimeUtc = File.GetLastWriteTimeUtc(path); } catch { LastWriteTimeUtc = DateTime.MinValue; }
        }
    }
}

