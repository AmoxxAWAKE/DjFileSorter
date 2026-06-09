namespace DjFileSorter.Models
{
    public class SortProgress
    {
        public int Current { get; set; }
        public int Total { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string FolderName { get; set; } = string.Empty;
    }
}
