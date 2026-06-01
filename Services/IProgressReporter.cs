using DjFileSorter.Models;

namespace DjFileSorter.Services
{
    public interface IProgressReporter
    {
        void Report(SortProgress progress);
    }
}
