using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
// Note: Avoid adding 'using TagLib;' at file scope to prevent ambiguity with System.IO.File

namespace DjFileSorter.Services
{
    public class DuplicateDetector
    {
        private readonly ILogger _logger;
        private readonly string _basePath;
        private readonly IDuplicateResolver _resolver;

        public DuplicateDetector(ILogger logger, string basePath, IDuplicateResolver resolver)
        {
            _logger = logger;
            _basePath = basePath;
            _resolver = resolver ?? throw new ArgumentNullException(nameof(resolver));
        }

        public List<string> RemoveDuplicates(List<string> files, out List<string> duplicates)
        {
            duplicates = new List<string>();
            if (files == null || files.Count == 0) return new List<string>();

            var groups = files.GroupBy(f =>
            {
                try
                {
                    var fi = new FileInfo(f);
                    return (fi.Length, Path.GetFileName(f));
                }
                catch
                {
                    return (0L, Path.GetFileName(f));
                }
            });

            var result = new List<string>();

            foreach (var g in groups)
            {
                var list = g.ToList();
                if (list.Count <= 1)
                {
                    result.AddRange(list);
                }
                else
                {
                    string best = _resolver.SelectBest(list) ?? list[0];
                    result.Add(best);
                    foreach (var file in list)
                    {
                        if (!string.Equals(file, best, StringComparison.OrdinalIgnoreCase))
                            duplicates.Add(file);
                    }
                }
            }

            _logger.Info($"DuplicateDetector: {duplicates.Count} Duplikate gefunden.");
            return result;
        }
    }
}
