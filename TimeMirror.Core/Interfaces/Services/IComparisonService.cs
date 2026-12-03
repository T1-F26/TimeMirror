using System.Threading.Tasks;
using TimeMirror.Core.Models;

namespace TimeMirror.Core.Interfaces.Services
{
    public interface IComparisonService
    {
        Task<ComparisonSummary> GetComparisonAsync(int userId);
    }
}
