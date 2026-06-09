using System;
using System.Collections.Generic;
using System.Linq;
using TagLib;

namespace DjFileSorter.Services
{
    public class DefaultDuplicateResolver : IDuplicateResolver
    {
        public string SelectBest(IEnumerable<string> candidates)
        {
            if (candidates == null) throw new ArgumentNullException(nameof(candidates));
            var list = candidates.ToList();
            if (list.Count == 0) return string.Empty;
            if (list.Count == 1) return list[0];

            string best = list[0];
            int bestBitrate = -1;

            foreach (var file in list)
            {
                try
                {
                    using var tfile = global::TagLib.File.Create(file);
                    int br = tfile.Properties.AudioBitrate;
                    if (br > bestBitrate)
                    {
                        bestBitrate = br;
                        best = file;
                    }
                }
                catch
                {
                    if (best == null) best = file;
                }
            }

            return best;
        }
    }
}
