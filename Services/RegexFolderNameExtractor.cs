using System.Text.RegularExpressions;

namespace DjFileSorter.Services
{
    public class RegexFolderNameExtractor : IFolderNameExtractor
    {
        private readonly Regex regex = new Regex(@"^[A-Za-z0-9]+", RegexOptions.Compiled);

        public string Extract(string fileName)
        {
            var match = regex.Match(fileName);
            return match.Success ? match.Value : "Unsortiert";
        }
    }
}
