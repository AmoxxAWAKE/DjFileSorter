using DjFileSorter.Models;
using System.Threading.Tasks;

namespace DjFileSorter.Services
{
    public interface IFileSorter
    {
        Task<SortResult> SortAsync();
    }
}
