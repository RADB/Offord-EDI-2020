using System.Threading.Tasks;

namespace EDI.Web.Interfaces
{
    public interface ICurrentYearService
    {
        Task<int> GetCurrentYearIdAsync();
        Task<int> GetCurrentEdiYearAsync();
        void Invalidate();
    }
}

