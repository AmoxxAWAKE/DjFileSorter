using System.Collections.Generic;

namespace DjFileSorter.Services
{
    public interface IDuplicateResolver
    {
        // Return the file path that should be kept among the provided candidates
        string SelectBest(IEnumerable<string> candidates);
    }
}
