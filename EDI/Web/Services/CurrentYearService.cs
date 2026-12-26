using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using EDI.Infrastructure.Data;
using EDI.Web.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using StackExchange.Profiling;



namespace EDI.Web.Services
{
    public class CurrentYearService : ICurrentYearService
    {
        private const string CacheKeyYearId = "EDI:CurrentYearId";
        private const string CacheKeyEdiYear = "EDI:CurrentEdiYear";

        private readonly ServiceContext _db;
        private readonly IMemoryCache _cache;

        private static readonly SemaphoreSlim _lock = new SemaphoreSlim(1, 1);
        private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(10);

        public CurrentYearService(ServiceContext db, IMemoryCache cache)
        {
            _db = db;
            _cache = cache;
        }

        public void Invalidate()
        {
            _cache.Remove(CacheKeyYearId);
            _cache.Remove(CacheKeyEdiYear);
        }

        public async Task<int> GetCurrentEdiYearAsync()
        {
            await EnsureCachedAsync();
            return _cache.Get<int>(CacheKeyEdiYear);
        }

        public async Task<int> GetCurrentYearIdAsync()
        {
            await EnsureCachedAsync();
            return _cache.Get<int>(CacheKeyYearId);
        }

        private async Task EnsureCachedAsync()
        {
            using (MiniProfiler.Current.Step("CurrentYearService: Load YearId from DB (cache miss)"))

            // Fast path: both values already cached
            if (_cache.TryGetValue(CacheKeyYearId, out int _) &&
            _cache.TryGetValue(CacheKeyEdiYear, out int _))
            {
                return;
            }

            await _lock.WaitAsync();
            try
            {
                // Double-check after entering lock
                if (_cache.TryGetValue(CacheKeyYearId, out int _) &&
                    _cache.TryGetValue(CacheKeyEdiYear, out int _))
                {
                    return;
                }

                var yearValue = await _db.SystemConfigurations
                    .AsNoTracking()
                    .Where(x => x.FieldName == "Year")
                    .Select(x => x.FieldValue)
                    .SingleAsync();

                var ediYear = int.Parse(yearValue);

                var yearId = await _db.Years
                    .AsNoTracking()
                    .Where(y => y.Ediyear == ediYear)
                    .Select(y => y.Id)
                    .SingleAsync();

                _cache.Set(CacheKeyEdiYear, ediYear, CacheDuration);
                _cache.Set(CacheKeyYearId, yearId, CacheDuration);
            }
            finally
            {
                _lock.Release();
            }
        }
    }
}

