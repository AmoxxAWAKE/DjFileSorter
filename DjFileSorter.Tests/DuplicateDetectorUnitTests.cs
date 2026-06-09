using DjFileSorter.Services;
using System.Collections.Generic;
using Xunit;

namespace DjFileSorter.Tests
{
    public class DuplicateDetectorUnitTests
    {
        [Fact]
        public void RemoveDuplicates_NoFiles_ReturnsEmpty()
        {
            var logger = new LoggerService();
            var resolver = new DefaultDuplicateResolver();
            var detector = new DuplicateDetector(logger, "C:\\", resolver);
            var result = detector.RemoveDuplicates(new List<string>(), out var duplicates);
            Assert.Empty(result);
            Assert.Empty(duplicates);
        }
    }
}
