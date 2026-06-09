using System;
using System.IO;

namespace DjFileSorter.Services
{
    public class SafeFileMover : IFileMover
    {
        public void Move(string source, string target)
        {
            if (string.IsNullOrWhiteSpace(source)) throw new ArgumentNullException(nameof(source));
            if (string.IsNullOrWhiteSpace(target)) throw new ArgumentNullException(nameof(target));

            string targetDir = Path.GetDirectoryName(target) ?? throw new InvalidOperationException("Ungültiger Zielpfad");
            Directory.CreateDirectory(targetDir);

            string tempTarget = target + ".tmp";

            File.Copy(source, tempTarget, true);

            if (File.Exists(target))
                File.Delete(target);

            File.Move(tempTarget, target);

            File.Delete(source);
        }
    }
}
