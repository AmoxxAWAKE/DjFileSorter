using DjFileSorter.Models;
using System.Collections.Generic;

namespace DjFileSorter.Services
{
    public interface IProgressReporter
    {
        void Report(SortProgress progress);
        void ReportDuplicates(IEnumerable<string> duplicates);
    }
}
