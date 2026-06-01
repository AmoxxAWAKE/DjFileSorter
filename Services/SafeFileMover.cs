using System.IO;

namespace DjFileSorter.Services
{
    public class SafeFileMover : IFileMover
    {
        public void Move(string source, string target)
        {
            if (File.Exists(target))
            {
                string dir = Path.GetDirectoryName(target);
                string name = Path.GetFileNameWithoutExtension(target);
                string ext = Path.GetExtension(target);

                int counter = 1;
                string newTarget;

                do
                {
                    newTarget = Path.Combine(dir, $"{name}_{counter}{ext}");
                    counter++;
                }
                while (File.Exists(newTarget));

                target = newTarget;
            }

            File.Move(source, target);
        }
    }
}
