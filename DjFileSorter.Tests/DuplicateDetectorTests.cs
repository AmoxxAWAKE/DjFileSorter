using DjFileSorter.Services;
using System.Collections.Generic;
using Xunit;

namespace DjFileSorter.Tests
{
    public class DuplicateDetectorTests
    {
        [Fact]
        public void Resolver_SelectsBest_ReturnsNonNull()
        {
            var resolver = new DefaultDuplicateResolver();
            var candidates = new List<string> { "a.mp3", "b.mp3" };
            var best = resolver.SelectBest(candidates);
            Assert.False(string.IsNullOrEmpty(best));
        }
    }
}
