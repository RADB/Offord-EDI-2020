using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using EDI.ApplicationCore.Entities;
using EDI.ApplicationCore.Interfaces;
using EDI.ApplicationCore.Specifications;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Ardalis.GuardClauses;
using EDI.Web.Models;
using EDI.Web.Interfaces;
using Microsoft.Extensions.Options;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using EDI.Infrastructure.Identity;
using EDI.Infrastructure.Interfaces;
using Serilog;
using System.Net.Mail;
using System.Text;
using System.IO;
using Microsoft.AspNetCore.Hosting;
using System.Reflection;
using EDI.Web.Lib;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.AspNetCore.Components.Authorization;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using EDI.Web.Extensions;
using EDI.Infrastructure.Data;
using Syncfusion.XlsIO;
using EDI.ApplicationCore.Models;
using static EDI.Web.Data.Enumerations;
using System.Linq.Dynamic.Core;
using EDI.Web.Data;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Dynamic;
using MessagePack;

namespace EDI.Web.Services
{
    public class SharedService: ISharedService
    {
        private readonly ILogger<AccountService> _logger;
        private readonly IAsyncIdentityRepository _accountRepository;
        private readonly IAsyncRepository<Country> _countryRepository;
        private readonly IAsyncRepository<Province> _provinceRepository;
        private readonly IAsyncRepository<FileImport> _fileRepository;
        private readonly IAsyncRepository<Site> _siteRepository;
        private readonly IAsyncRepository<Coordinator> _coordinatorRepository;
        private readonly IAsyncRepository<Year> _yearRepository;
        private readonly IAsyncRepository<Gender> _genderRepository;
        private readonly IAsyncRepository<School> _schoolRepository;
        private readonly IAsyncRepository<LookupSetOption> _lookupSetOptionRepository;
        private readonly IAsyncRepository<Teacher> _teacherRepository;
        private readonly IAsyncRepository<Child> _childRepository;
        private readonly IAsyncRepository<FileImport> _fileImportRepository;
        private readonly IAsyncRepository<QuestionnairesDataDemographic> _questionnairesDataDemographic;
        private readonly IAsyncRepository<QuestionnairesDataSectionA> _questionnairesDataSectionA;
        private readonly IAsyncRepository<QuestionnairesDataSectionB> _questionnairesDataSectionB;
        private readonly IAsyncRepository<QuestionnairesDataSectionC> _questionnairesDataSectionC;
        private readonly IAsyncRepository<QuestionnairesDataSectionD> _questionnairesDataSectionD;
        private readonly IAsyncRepository<QuestionnairesDataSectionE> _questionnairesDataSectionE;
        private readonly IAsyncRepository<InputType> _inputTypeRepository;
        private readonly IAsyncRepository<Orientation> _orientationRepository;
        private readonly IAsyncRepository<LookupSet> _lookupRepository;
        // private readonly IAsyncRepository<TeacherFeedbackForm> _feedbackRepository;
        private readonly IAsyncRepository<QuestionnairesDataTeacherProfile> _profileRepository;
        private readonly IAsyncRepository<UserSessions> _usersessionsRepository;
        private readonly IAsyncRepository<Translation> _tranRepository;
        private readonly UserManager<EDIApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly AuthenticationStateProvider _authenticationStateProvider;
        private EDIAppSettings EDIAppSettings { get; set; }
        private readonly ServiceContext _dbContext;
        private readonly AppIdentityDbContext _identityContext;
        private IHostEnvironment _hostingEnvironment;
        private readonly IEmailSender _emailSender;
        private UserSettings _userSettings { get; set; }
        private LanguageSettings _languageSettings { get; set; }
        private readonly IMemoryCache _cache;
        private const int TOKEN_REPLACEMENT_IN_SECONDS = 10 * 60;
        private static string AccessToken { get; set; }
        private const string FrenchTranslationsCacheKey = "translations:fr:dict";      
        private const string CacheKey_YearId = "config:YearId";
        private const string CacheKey_SystemYearValue = "config:SystemYearValue";
        private readonly IDbContextFactory<ServiceContext> _dbFactory;

        public SharedService(
            ILoggerFactory loggerFactory,
            UserManager<EDIApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IAsyncRepository<Country> countryRepository,
            IAsyncRepository<Province> provinceRepository,
            IAsyncRepository<FileImport> fileRepository,
            IAsyncRepository<Site> siteRepository,
            IAsyncRepository<Coordinator> coordinatorRepository,
            IAsyncRepository<Gender> genderRepository,
            IAsyncRepository<Year> yearRepository,
            IAsyncRepository<School> schoolRepository,
            IAsyncRepository<Teacher> teacherRepository,
            IAsyncRepository<Child> childRepository,
            IAsyncRepository<FileImport> fileImportRepository,
            IAsyncRepository<QuestionnairesDataDemographic> questionnairesDataDemographic,
            IAsyncRepository<QuestionnairesDataSectionA> questionnairesDataSectionA,
            IAsyncRepository<QuestionnairesDataSectionB> questionnairesDataSectionB,
            IAsyncRepository<QuestionnairesDataSectionC> questionnairesDataSectionC,
            IAsyncRepository<QuestionnairesDataSectionD> questionnairesDataSectionD,
            IAsyncRepository<QuestionnairesDataSectionE> questionnairesDataSectionE,
            IAsyncRepository<InputType> inputTypeRepository,
            IAsyncRepository<Orientation> orientationRepository,
            IAsyncRepository<LookupSet> lookupRepository,
            IAsyncRepository<UserSessions> usersessionsRepository,
        //    IAsyncRepository<LookupSetOption> lookupSetOptionsRepository,
        // IAsyncRepository<TeacherFeedbackForm> feedbackRepository,
        //IAsyncRepository<TeacherParticipationForm> participationRepository,
            IAsyncRepository<QuestionnairesDataTeacherProfile> profileRepository,
            IAsyncIdentityRepository accountRepository,
            IAsyncRepository<Translation> tranRepository,
            IHostEnvironment hostingEnvironment,
            IHttpContextAccessor httpContextAccessor,
            IEmailSender emailSender,
            AuthenticationStateProvider authenticationStateProvider,
            ServiceContext dbContext,
            AppIdentityDbContext identityContext,
            UserSettings UserSettings,
            LanguageSettings languageSettings,
            IMemoryCache cache,
            IDbContextFactory<ServiceContext> dbFactory,
            IOptions<EDIAppSettings> settings)
        {
            _logger = loggerFactory.CreateLogger<AccountService>();
            _httpContextAccessor = httpContextAccessor;
            _userManager = userManager;
            _roleManager = roleManager;
            _countryRepository = countryRepository;
            _provinceRepository = provinceRepository;
            _fileRepository = fileRepository;
            _tranRepository = tranRepository;
            _accountRepository = accountRepository;
            _siteRepository = siteRepository;
            _coordinatorRepository = coordinatorRepository;
            _genderRepository = genderRepository;
            _yearRepository = yearRepository;
            _schoolRepository = schoolRepository;
        //  _lookupSetOptionRepository=lookupSetOptionsRepository;
            _teacherRepository = teacherRepository;
            _childRepository = childRepository;
            _questionnairesDataDemographic = questionnairesDataDemographic;
            _questionnairesDataSectionA = questionnairesDataSectionA;
            _questionnairesDataSectionB = questionnairesDataSectionB;
            _questionnairesDataSectionC = questionnairesDataSectionC;
            _questionnairesDataSectionD = questionnairesDataSectionD;
            _questionnairesDataSectionE = questionnairesDataSectionE;
            _inputTypeRepository = inputTypeRepository;
            _orientationRepository = orientationRepository;
            _usersessionsRepository = usersessionsRepository;
            _lookupRepository = lookupRepository;
            //_feedbackRepository = feedbackRepository;
            _profileRepository = profileRepository;
            _fileImportRepository = fileImportRepository;
            _hostingEnvironment = hostingEnvironment;
            _authenticationStateProvider = authenticationStateProvider;
            _dbContext = dbContext;
            _identityContext = identityContext;
            _emailSender = emailSender;
            _userSettings = UserSettings;
            _languageSettings = languageSettings;
            _cache = cache;
            _dbFactory = dbFactory;
            EDIAppSettings = settings.Value;
        }
        /*public List<LookupSetOption> GetLookupSetOptions(int LookupSetId)
        {
            return _lookupSetOptionRepository.GetByIdAsync(LookupSetId)
        }*/

        public string GetContentRootFolder()
        {
            string folderName = "Upload";
            string webRootPath = _hostingEnvironment.ContentRootPath + @"\wwwroot";
            string newPath = Path.Combine(webRootPath, folderName);

            if (!Directory.Exists(newPath))
            {
                Directory.CreateDirectory(newPath);
            }
            
            return newPath;
        }

        private int GetYearIdCached()
        {
            // Cache the configured EDI year value (string) from SystemConfigurations
            var yearValue = _cache.GetOrCreate(CacheKey_SystemYearValue, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(12);
                entry.SlidingExpiration = TimeSpan.FromHours(2);

                // NOTE: AsNoTracking reduces overhead
                return _dbContext.SystemConfigurations
                    .AsNoTracking()
                    .Where(s => s.FieldName == "Year")
                    .Select(s => s.FieldValue)
                    .SingleOrDefault();
            });

            if (string.IsNullOrWhiteSpace(yearValue))
                return 0;

            // Cache the derived YearId from LUData.Years
            return _cache.GetOrCreate(CacheKey_YearId, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(12);
                entry.SlidingExpiration = TimeSpan.FromHours(2);

                // Your Years.Ediyear is smallint nullable in the SQL shown
                if (!short.TryParse(yearValue, out var ediYear))
                    return 0;

                return _dbContext.Years
                    .AsNoTracking()
                    .Where(y => y.Ediyear == ediYear)
                    .Select(y => y.Id)
                    .SingleOrDefault();
            });
        }

        /// <summary>
        /// Call this after an admin changes the configured "Year"
        /// so users pick up the new year immediately.
        /// </summary>
        public void InvalidateYearCache()
        {
            _cache.Remove(CacheKey_SystemYearValue);
            _cache.Remove(CacheKey_YearId);
        }

public async Task<IEnumerable<SelectListItem>> GetCountries()
    {
        WriteLogs("GetCountries started by:" + _userSettings.UserName, true);

        // CountryId is int (non-nullable) in SchoolItemViewModel => use "0"
        var items = new List<SelectListItem>
    {
        new SelectListItem { Value = "0", Text = "Choose One...", Selected = true }
    };

        try
        {
            var yearId = _userSettings.YearId;

            await using var ctx = await _dbFactory.CreateDbContextAsync();

            var rows = await ctx.Countries
                .AsNoTracking()
                .Where(c => c.YearId == yearId)          // ✅ filter by user session year
                .OrderBy(c => c.English)
                .Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.English
                })
                .ToListAsync();

            items.AddRange(rows);
            return items;
        }
        catch (Exception ex)
        {
            WriteLogs("GetCountries failed: " + ex, false);
            return items; // always return at least "Choose One..."
        }
    }

    public async Task<IEnumerable<SelectListItem>> GetProvinces(int countryid)
        {
            
            WriteLogs("GetProvinces started by:" + _userSettings.UserName, true);

            try
            {
                var items = new List<SelectListItem>
                {
                    new SelectListItem() { Value = "0", Text = "Choose One...", Selected = true }
                };

                if (countryid > 0)
                {
                    var filterSpecification = new ProvinceFilterSpecification(countryid);
                    var province = await _provinceRepository.ListAsync(filterSpecification);

                    var ordered = province.OrderBy(t => t.English);

                    foreach (Province prov in ordered)
                    {
                        items.Add(new SelectListItem() { Value = prov.Id.ToString(), Text = prov.English });
                    }
                }

                return items;
            }
            catch (Exception ex)
            {
                WriteLogs("GetProvinces failed:" + ex.Message, false);

                var vm = new List<SelectListItem>();

                return vm;
            }
        }

        public async Task<IEnumerable<SelectListItem>> GetSites()
        {
            WriteLogs("GetSites started by:" + _userSettings.UserName, true);

            try
            {
                var yearId = _userSettings.YearId;

                // Optional cache: Sites list is small and doesn't change often
                var cacheKey = $"sites:selectlist:year:{yearId}";

                if (_cache.TryGetValue(cacheKey, out List<SelectListItem> cached))
                    return cached;

                await using var ctx = await _dbFactory.CreateDbContextAsync();

                // Query only what you need for the dropdown
                var items = await ctx.Sites
                    .AsNoTracking()
                    .Where(s => s.YearId == yearId)
                    .OrderBy(s => s.SiteNumber)
                    .Select(s => new SelectListItem
                    {
                        Value = s.Id.ToString(),
                        Text = s.SiteNumber
                    })
                    .ToListAsync();

                // For int? binding: empty string => null
                items.Insert(0, new SelectListItem
                {
                    Value = "0",
                    Text = "Choose One...",
                    Selected = true
                });

                // Cache for a short time (tune as desired)
                _cache.Set(cacheKey, items, new MemoryCacheEntryOptions
                {
                    SlidingExpiration = TimeSpan.FromMinutes(30),
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(6)
                });

                return items;
            }
            catch (Exception ex)
            {
                // Log full exception so you see stack trace / inner exceptions
                WriteLogs("GetSites failed: " + ex, false);

                // Always return at least the default option to keep UI sane
                return new List<SelectListItem>
        {
            new SelectListItem { Value = "0", Text = "Choose One...", Selected = true }
        };
            }
        }

        //public async Task<IEnumerable<SelectListItem>> GetSites()
        //{

        //    WriteLogs("GetSites started by:" + _userSettings.UserName, true);

        //    try
        //    {
        //        var sites = _siteRepository.ListAllSites().Where(t=>t.YearId == _userSettings.YearId).OrderBy(t => t.SiteNumber);

        //        var items = new List<SelectListItem>
        //        {
        //            new SelectListItem() { Value = null, Text = "Choose One...", Selected = true }
        //        };

        //        foreach (var site in sites)
        //        {
        //            items.Add(new SelectListItem() { Value = site.Id.ToString(), Text = site.SiteNumber });
        //        }

        //        return items;
        //    }
        //    catch (Exception ex)
        //    {
        //        WriteLogs("GetSites failed:" + ex.Message, false);

        //        var vm = new List<SelectListItem>();

        //        return vm;
        //    }
        //}

        //public async Task<IEnumerable<SelectListItem>> GetCoordinators()
        //{

        //    WriteLogs("GetCoordinators started by:" + _userSettings.UserName, true);

        //    try
        //    {
        //        var coordinators = _coordinatorRepository.ListAllCoordinators().OrderBy(t => t.CoordinatorName);

        //        var items = new List<SelectListItem>
        //        {
        //            new SelectListItem() { Value = null, Text = "Choose One...", Selected = true }
        //        };

        //        foreach (var coordinator in coordinators)
        //        {
        //            items.Add(new SelectListItem() { Value = coordinator.Id.ToString(), Text = coordinator.CoordinatorName });
        //        }

        //        return items;
        //    }
        //    catch (Exception ex)
        //    {
        //        WriteLogs("GetCoordinators failed:" + ex.Message, false);

        //        var vm = new List<SelectListItem>();

        //        return vm;
        //    }
        //}



        public async Task<IEnumerable<SelectListItem>> GetCoordinators()
        {
            WriteLogs("GetCoordinators started by:" + _userSettings.UserName, true);

            try
            {
                var yearId = _userSettings.YearId;

                await using var ctx = await _dbFactory.CreateDbContextAsync();

                var items = await ctx.Coordinators
                    .AsNoTracking()
                    .Where(c => c.YearId == yearId)   // ✅ year is from UserSettings
                    .OrderBy(c => c.CoordinatorName)
                    .Select(c => new SelectListItem
                    {
                        Value = c.Id.ToString(),
                        Text = c.CoordinatorName
                    })
                    .ToListAsync();

                // ✅ IMPORTANT for int? dropdown binding: empty string binds to null
                items.Insert(0, new SelectListItem
                {
                    Value = "",
                    Text = "Choose One...",
                    Selected = true
                });

                return items;
            }
            catch (Exception ex)
            {
                // Log full exception so you can see stack trace/inner exceptions
                WriteLogs("GetCoordinators failed: " + ex, false);

                // Return at least one option so the UI isn't totally blank
                return new List<SelectListItem>
        {
            new SelectListItem { Value = "", Text = "Choose One...", Selected = true }
        };
            }
        }



        //public async Task<IEnumerable<SelectListItem>> GetYears()
        //{

        //    WriteLogs("GetYears started by:" + _userSettings.UserName, true);

        //    try
        //    {
        //        var years = _yearRepository.ListAllYears().OrderBy(t => t.Ediyear);

        //        var items = new List<SelectListItem>
        //        {
        //            new SelectListItem() { Value = null, Text = "Choose One...", Selected = true }
        //        };

        //        foreach (var year in years)
        //        {
        //            items.Add(new SelectListItem() { Value = year.Id.ToString(), Text = year.Ediyear.Value.ToString() });
        //        }

        //        return items;
        //    }
        //    catch (Exception ex)
        //    {
        //        WriteLogs("GetYears failed:" + ex.Message, false);

        //        var vm = new List<SelectListItem>();

        //        return vm;
        //    }
        //}

        public async Task<IEnumerable<SelectListItem>> GetYears()
        {
            WriteLogs("GetYears started by:" + _userSettings.UserName, true);

            try
            {
                await using var ctx = await _dbFactory.CreateDbContextAsync();

                var items = await ctx.Years
                    .AsNoTracking()
                    .OrderBy(y => y.Ediyear)
                    .Select(y => new SelectListItem
                    {
                        Value = y.Id.ToString(),
                        Text = y.Ediyear.HasValue ? y.Ediyear.Value.ToString() : ""
                    })
                    .ToListAsync();

                items.Insert(0, new SelectListItem
                {
                    Value = "",
                    Text = "Choose One...",
                    Selected = true
                });

                return items;
            }
            catch (Exception ex)
            {
                WriteLogs("GetYears failed: " + ex, false);

                return new List<SelectListItem>
        {
            new SelectListItem { Value = "", Text = "Choose One...", Selected = true }
        };
            }
        }

        public async Task<IEnumerable<SelectListItem>> GetGenders()
        {
            
            WriteLogs("GetGenders started by:" + _userSettings.UserName, true);

            try
            {
                var genders = _genderRepository.ListAllGenders().Where(t => t.YearId == _userSettings.YearId).OrderBy(t => t.English);

                var items = new List<SelectListItem>
                {
                    new SelectListItem() { Value = null, Text = "Choose One...", Selected = true }
                };

                foreach (var gender in genders)
                {
                    items.Add(new SelectListItem() { Value = gender.Id.ToString(), Text = gender.English });
                }

                return items;
            }
            catch (Exception ex)
            {
                WriteLogs("GetGenders failed:" + ex.Message, false);

                var vm = new List<SelectListItem>();

                return vm;
            }
        }


        public async Task<IEnumerable<SelectListItem>> GetSchools(int? siteid)
        {
            WriteLogs("GetSchools started by:" + _userSettings.UserName, true);

            // Always include a default option so UI never shows an empty dropdown
            var defaultList = new List<SelectListItem>
    {
            new SelectListItem { Value = "0", Text = "Choose One...", Selected = true }
    };

            try
            {
                if (siteid <= 0)
                    return defaultList;

                var yearId = _userSettings.YearId;

                // Optional caching: keyed by year + site
                var cacheKey = $"schools:selectlist:year:{yearId}:site:{siteid}";
                if (_cache.TryGetValue(cacheKey, out List<SelectListItem> cached))
                    return cached;

                await using var ctx = await _dbFactory.CreateDbContextAsync();

                // Query only what we need for the dropdown
                var items = await ctx.Schools
                    .AsNoTracking()
                    .Where(s => s.YearId == yearId && s.SiteId == siteid)
                    .OrderBy(s => s.SchoolName)
                    .Select(s => new SelectListItem
                    {
                        Value = s.Id.ToString(),
                        Text = s.SchoolName
                    })
                    .ToListAsync();

                items.Insert(0, defaultList[0]);

                // Cache for a while (tune as needed)
                _cache.Set(cacheKey, items, new MemoryCacheEntryOptions
                {
                    SlidingExpiration = TimeSpan.FromMinutes(30),
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(6)
                });

                return items;
            }
            catch (Exception ex)
            {
                // Log full exception (includes stack + inner exceptions)
                WriteLogs("GetSchools failed: " + ex, false);
                return defaultList;
            }
        }

        //public async Task<IEnumerable<SelectListItem>> GetSchools(int siteid)
        //{

        //    WriteLogs("GetSchools started by:" + _userSettings.UserName, true);

        //    try
        //    {
        //        var items = new List<SelectListItem>
        //        {
        //            new SelectListItem() { Value = "0", Text = "Choose One...", Selected = true }
        //        };

        //        if (siteid > 0)
        //        {
        //            var filterSpecification = new SchoolFilterSpecification(siteid, _userSettings.YearId);
        //            var school = await _schoolRepository.ListAsync(filterSpecification);

        //            var ordered = school.OrderBy(t => t.SchoolName);

        //            foreach (School sch in ordered)
        //            {
        //                items.Add(new SelectListItem() { Value = sch.Id.ToString(), Text = sch.SchoolName });
        //            }
        //        }

        //        return items;
        //    }
        //    catch (Exception ex)
        //    {
        //        WriteLogs("GetSchools failed:" + ex.Message, false);

        //        var vm = new List<SelectListItem>();

        //        return vm;
        //    }
        //}

        public async Task<IEnumerable<SelectListItem>> GetTeachers(int schoolid)
        {
            WriteLogs("GetTeachers started by:" + _userSettings.UserName, true);

            // Always return at least the default option so the UI never goes blank
            var items = new List<SelectListItem>
    {
        new SelectListItem { Value = "0", Text = "Choose One...", Selected = true }
    };

            try
            {
                if (schoolid <= 0)
                    return items;

                var yearId = _userSettings.YearId;

                var cacheKey = $"teachers:selectlist:year:{yearId}:school:{schoolid}";
                if (_cache.TryGetValue(cacheKey, out List<SelectListItem> cached))
                    return cached;

                await using var ctx = await _dbFactory.CreateDbContextAsync();

                var rows = await ctx.Teachers
                    .AsNoTracking()
                    .Where(t => t.YearId == yearId && t.SchoolId == schoolid)
                    .OrderBy(t => t.TeacherName)
                    .Select(t => new SelectListItem
                    {
                        Value = t.Id.ToString(),
                        Text = t.TeacherName
                    })
                    .ToListAsync();

                items.AddRange(rows);

                _cache.Set(cacheKey, items, new MemoryCacheEntryOptions
                {
                    SlidingExpiration = TimeSpan.FromMinutes(30),
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(6)
                });
                return items;
            }
            catch (Exception ex)
            {
                // Log full exception to help diagnose issues
                WriteLogs("GetTeachers failed: " + ex, false);
                return items;
            }
        }

        public async Task<ErrorViewModel> UploadTranslationData(Syncfusion.Blazor.Inputs.UploadFiles file)
        {
            WriteLogs("UploadTranslationData started by:" + _userSettings.UserName, true);
            ErrorViewModel error = new ErrorViewModel();

            string errormessage = string.Empty;
            string message = string.Empty;

            try
            {
                if (file.File.Size > 0)
                {
                    string folderName = "Upload";
                    string webRootPath = _hostingEnvironment.ContentRootPath + @"\wwwroot";
                    string newPath = Path.Combine(webRootPath, folderName);

                    if (!Directory.Exists(newPath))
                    {
                        Directory.CreateDirectory(newPath);
                    }
                    string fileName = string.Format("Translations{0}.xlsx", DateTime.Now.ToString("yyyyMMdd_HHmmss"));
                    string fullPath = Path.Combine(newPath, fileName);

                    var columnHeaders = new string[]
                    {
                        "English",
                        "French"
                    };


                    // breaking change https://blazor.syncfusion.com/documentation/release-notes/21.1.35?type=all#breaking-changes-7
                    //https://www.syncfusion.com/forums/181370/file-upload-stream-write-error?reply=SFpz23 - not working
                    //using (Stream fileStream = file.Stream)
                    /*if (File.Exists(fullPath))
                        {
                        File.Delete(fullPath);
                    }*/

                    // writes the file first
                    FileStream fileStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write);

                    await file.File.OpenReadStream(long.MaxValue).CopyToAsync(fileStream);
                    fileStream.Close();

                    //using (Stream fileStream = file.Stream)                    
                    //{
                        using (ExcelEngine excelEngine = new ExcelEngine())
                        {
                            FileStream inputStream = new FileStream(fullPath, FileMode.Open);

                            Syncfusion.XlsIO.IWorkbook workbook = excelEngine.Excel.Workbooks.Open(inputStream, ExcelOpenType.Automatic, ExcelParseOptions.Default);
                            // set the stream position to zero
                            inputStream.Position = 0;

                            //Syncfusion.XlsIO.IWorkbook workbook = excelEngine.Excel.Workbooks.Open(fileStream, ExcelOpenType.Automatic, ExcelParseOptions.Default); ;

                            //Get the first worksheet in the workbook into IWorksheet
                            IWorksheet worksheet = workbook.Worksheets[0];

                            IRange firstrow = worksheet.Rows[0];

                            int cellCount = firstrow.LastColumn;

                            for (int j = 0; j < cellCount; j++)
                            {
                                if (j > 1)
                                    break;

                                var cell = firstrow.Cells[j];
                                if ((cell == null || string.IsNullOrWhiteSpace(cell.CalculatedValue)) || cell.CalculatedValue.ToLower() != columnHeaders[j].Trim().ToLower())
                                {
                                    errormessage = "This Excel file is invalid";

                                    error.message = message;
                                    error.errormessage = errormessage;
                                    return error;
                                }
                            }

                            var optionsBuilder = new DbContextOptionsBuilder<ServiceContext>();
                            optionsBuilder.UseSqlServer(ConnectionStrings.ServiceConnection());
                            using (ServiceContext servicecontext = new ServiceContext(optionsBuilder.Options))
                            {
                                int firstRow = worksheet.UsedRange.Row;
                                int lastRow = worksheet.UsedRange.LastRow;

                                for (int i = firstRow; i < lastRow; i++) //Read Excel File
                                {
                                    IRange row = worksheet.Rows[i];
                                    if (row == null) continue;
                                    if (row.IsBlank) continue;

                                    var english = row.Cells[0]?.CalculatedValue.Trim();

                                    var translate = servicecontext.Translations.Where(p => p.English == english).FirstOrDefault();

                                    if (translate == null)
                                    {
                                        var _translate = new Translation();
                                        _translate.English = english;
                                        _translate.French = row.Cells[1]?.CalculatedValue.Trim();
                                        _translate.CreatedDate = DateTime.Now;
                                        _translate.CreatedBy = _userSettings.UserName;
                                        _translate.ModifiedDate = DateTime.Now;
                                        _translate.ModifiedBy = _userSettings.UserName;

                                        await _tranRepository.AddAsync(_translate);

                                        error.message = "file has been imported successfully.";
                                    }
                                    else
                                    {
                                        var french = row.Cells[1]?.CalculatedValue.Trim();
                                        if (!string.IsNullOrEmpty(french) && translate.French.ToLower().Trim() != french.ToLower())
                                        {
                                            translate.French = french;

                                            translate.CreatedDate = DateTime.Now;
                                            translate.CreatedBy = _userSettings.UserName;
                                            translate.ModifiedDate = DateTime.Now;
                                            translate.ModifiedBy = _userSettings.UserName;

                                            await _tranRepository.UpdateAsync(translate);

                                            error.message = "file has been imported successfully.";
                                        }
                                    }
                                }
                            }
                        }

                        //if (string.IsNullOrEmpty(error.errormessage))
                        //{
                        //    if (File.Exists(fullPath))
                        //    {
                        //        File.Delete(fullPath);
                        //    }

                        //    FileStream filestream = new FileStream(fullPath, FileMode.Create, FileAccess.Write);
                        //    file.Stream.WriteTo(filestream);
                        //    filestream.Close();
                        //    file.Stream.Close();
                        //}
                    //} using filestream
                }
                else
                {
                    errormessage = "The file is invalid!";
                }

                return error;
            }
            catch (Exception ex)
            {
                WriteLogs("UploadTranslationData failed:" + ex.Message, false);

                errormessage = "File imports failed. Please check the log file for more information.";

                error.message = message;
                error.errormessage = errormessage;
                return error;
            }
        }

        //public string GetTranslate(string english)
        //{
        //    if (string.IsNullOrWhiteSpace(english))
        //        return string.Empty;

        //    // Normalize to reduce cache misses from accidental whitespace
        //    english = english.Trim();

        //    // English UI => no DB, no cache needed
        //    if (!string.Equals(_userSettings.Language, "French", StringComparison.OrdinalIgnoreCase))
        //        return english;

        //    // Load dictionary once into IMemoryCache
        //    var dict = _cache.GetOrCreate(FrenchTranslationsCacheKey, entry =>
        //    {
        //        entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(12);
        //        entry.SlidingExpiration = TimeSpan.FromHours(2);

        //        // 1 query pulls all translations (English/French)
        //        var rows = _dbContext.Translations
        //            .AsNoTracking()
        //            .Select(t => new { t.English, t.French })
        //            .ToList();

        //        // Build a case-insensitive dictionary, guard duplicates
        //        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        //        foreach (var r in rows)
        //        {
        //            if (string.IsNullOrWhiteSpace(r?.English))
        //                continue;

        //            var key = r.English.Trim();

        //            // Prefer a non-empty French translation, but always keep a value
        //            var value = string.IsNullOrWhiteSpace(r.French) ? key : r.French.Trim();

        //            // If duplicates exist, keep the first non-empty French encountered
        //            if (!map.TryGetValue(key, out var existing) || string.IsNullOrWhiteSpace(existing))
        //            {
        //                map[key] = value;
        //            }
        //        }

        //        return map;
        //    });

        //    // Lookup in memory
        //    return dict.TryGetValue(english, out var french) && !string.IsNullOrWhiteSpace(french)
        //        ? french
        //        : english;
        //}


        public string GetTranslate(string english)
        {
            if (string.IsNullOrWhiteSpace(english))
                return string.Empty;

            english = english.Trim();

            if (!string.Equals(_userSettings.Language, "French", StringComparison.OrdinalIgnoreCase))
                return english;

            var lazy = _cache.GetOrCreate(FrenchTranslationsCacheKey, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(12);
                entry.SlidingExpiration = TimeSpan.FromHours(2);

                return new Lazy<Dictionary<string, string>>(() =>
                {
                    var rows = _dbContext.Translations
                        .AsNoTracking()
                        .Where(t => t.English != null && t.English != "")
                        .Select(t => new { t.English, t.French })
                        .ToList();

                    var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                    foreach (var r in rows)
                    {
                        var key = r.English.Trim();
                        var value = string.IsNullOrWhiteSpace(r.French) ? key : r.French.Trim();

                        if (!map.TryGetValue(key, out var existing) || string.IsNullOrWhiteSpace(existing))
                            map[key] = value;
                    }

                    return map;
                });
            });

            var dict = lazy.Value;

            return dict.TryGetValue(english, out var french) && !string.IsNullOrWhiteSpace(french)
                ? french
                : english;
        }


        public string GetTranslateNewSingle(string english)
        {
            if (string.IsNullOrWhiteSpace(english))
                return string.Empty;

            english = english.Trim();

            if (!string.Equals(_userSettings.Language, "French", StringComparison.OrdinalIgnoreCase))
                return english;

            var cacheKey = $"translate:fr:{english}";

            return _cache.GetOrCreate(cacheKey, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(12);
                entry.SlidingExpiration = TimeSpan.FromHours(2);

                var french = _dbContext.Translations
                    .AsNoTracking()
                    .Where(t => t.English == english)
                    .Select(t => t.French)
                    .FirstOrDefault();

                return string.IsNullOrWhiteSpace(french) ? english : french;
            })!;
        }

        //public string GetTranslateOld(string english)
        //{
        //    if (string.IsNullOrEmpty(english))
        //        return string.Empty;
        //    else
        //    {
        //        if (_userSettings.Language == "French")
        //        {
        //            var optionsBuilder = new DbContextOptionsBuilder<ServiceContext>();
        //            optionsBuilder.UseSqlServer(ConnectionStrings.ServiceConnection());
        //            using (ServiceContext servicecontext = new ServiceContext(optionsBuilder.Options))
        //            {
        //                var translate = servicecontext.Translations.Where(e => e.English == english).FirstOrDefault();
        //                if (translate == null || string.IsNullOrEmpty(translate.French))
        //                    return english;
        //                else
        //                    return translate.French;
        //            }
        //        }
        //        else
        //            return english;
        //    }            
        //}

        public string GetImagePath()
        {
            string folderName = "UploadImages";
            string webRootPath = _hostingEnvironment.ContentRootPath + @"\wwwroot";
            string newPath = Path.Combine(webRootPath, folderName);

            if (!Directory.Exists(newPath))
            {
                Directory.CreateDirectory(newPath);
            }

            return folderName;
        }

        public async Task<string> SendTeacherPassword(Teacher teacher)
        {
            WriteLogs("SendPassword started by:" + _userSettings.UserName, true);
            string message = string.Empty;

            try
            {
                var password = GeneratePassword(teacher.Id);

                var _account = _identityContext.Users.Where(p => p.Id == teacher.UserId).FirstOrDefault();

                var newPassword = _userManager.PasswordHasher.HashPassword(_account, password);
                _account.PasswordHash = newPassword;
                _account.SecurityStamp = Guid.NewGuid().ToString();
                _account.NormalizedEmail = _account.Email.ToUpper();
                _account.NormalizedUserName = _account.UserName.ToUpper();

                await _identityContext.SaveChangesAsync();

                EmailModel email = new EmailModel();

                email.Subject = "Reset Password";
                email.From = EDIAppSettings.EmailFrom;
                //email.To = teacher.Email;
                email.To = "andrew@renner.ca";

                var user = _identityContext.Users.Where(p => p.Id == teacher.UserId).FirstOrDefault();

                string htmlString = string.Format(@"<html>
                      <body>
                      <p>Dear {0},</p>
                      <p>This email is to confirm that the password for your account has been reset: {1}</p>", teacher.TeacherName, password);
                string htmlString2 = @"<p>Please let us know if you have any questions or concerns.</p> 
                      <p>Thank you!<br><br>EDI<br />webmaster@e-edi.ca</p>
                      </body>
                      </html>";
                string htmlString4 = htmlString + htmlString2;

                email.Body = htmlString4;

                message = await SendEmail(email);

                return message;
            }
            catch (Exception ex)
            {
                WriteLogs("SendPassword failed:" + ex.Message, false);
                message = "Failed: " + ex.Message;
                return message;
            }
        }

        public async Task<string> SendEmail(EmailModel EmailModel)
        {
            string message = string.Empty;

            if(string.IsNullOrEmpty(EmailModel.To))
                EmailModel.To = EDIAppSettings.EmailTo;

            message = await _emailSender.SendEmailAsync(EmailModel);

            return message;
        }

        public async void SendException(string exceptionmsg, string innermsg, string filename, string methodname)
        {
            var errorslog = await Task.FromResult(_dbContext.SystemConfigurations.Where(s => s.FieldName == "Errors-Log").FirstOrDefault());

            if(bool.TryParse(errorslog.FieldValue, out bool value))
            {
                WriteLogs(string.Format("{0}:{1}:{2}:{3}", filename, methodname, exceptionmsg, innermsg), false);
            }

            var errorsemail = await Task.FromResult(_dbContext.SystemConfigurations.Where(s => s.FieldName == "Errors-Email").FirstOrDefault());

            if (bool.TryParse(errorsemail.FieldValue, out bool value2))
            {
                var EmailModel = new EmailModel();

                EmailModel.Subject = "System Exception";

                EmailModel.From = EDIAppSettings.EmailFrom;
                EmailModel.To = EDIAppSettings.EmailTo;
                //EmailModel.To = "Bryan.Deng@phri.ca";

                string htmlString = "<html><body><p>";
                string htmlString2 = "File: " + filename + "<br />";
                string htmlString3 = "Method: " + methodname + "<br />";
                string htmlString4 = exceptionmsg + "<br />";
                string htmlString5 = Regex.Replace(innermsg, "\r\\D\n?|\n\\D\r?", "</p><p>");
                string htmlString6 = "</p></body></html>";

                string htmlString7 = htmlString + htmlString2 + htmlString3 + htmlString4 + htmlString5 + htmlString6;

                EmailModel.Body = htmlString7;
                try
                {
                    await _emailSender.SendEmailAsync(EmailModel);
                }
                catch (Exception ex)
                {
                    WriteLogs("SendException failed:" + ex.Message, false);
                }

            }
        }

        public string GetConfigText(QuestionnairesConfiguration config)
        {
            return GetLanguageText(config.English, config.French);
        }

        public string GetHelpText(QuestionnairesConfiguration config)
        {
            return GetLanguageText(config.HelpTextEnglish, config.HelpTextFrench);
        }

        public string GetOptionText(LookupSetOption option)
        {
            return GetLanguageText(option.English, option.French);
        }

        public string GetQuestionnaireText(Questionnaire q)
        {
            return GetLanguageText(q.English, q.French);
        }
        private string GetLanguageText(string English, string French)
        {
            string LanguageText = "";

            if (_userSettings.Language.Equals("English"))
                LanguageText = English;
            else
                LanguageText = French;

            return LanguageText;
        }

        public IEnumerable<SelectListItem> GetInpuTypes()
        {

            WriteLogs("GetInpuTypes started by:" + _userSettings.UserName, true);

            try
            {
                var inputtypes = _inputTypeRepository.ListAllInputTypes().OrderBy(t => t.English);

                var items = new List<SelectListItem>
                {
                    new SelectListItem() { Value = null, Text = "Choose One...", Selected = true }
                };

                foreach (var inputtype in inputtypes)
                {
                    if (inputtype.YearId == _userSettings.YearId)
                        items.Add(new SelectListItem() { Value = inputtype.Id.ToString(), Text = inputtype.English });
                }


                return items;
            }
            catch (Exception ex)
            {
                WriteLogs("GetInpuTypes failed:" + ex.Message, false);

                var vm = new List<SelectListItem>();

                return vm;
            }
        }

        public IEnumerable<SelectListItem> GetOrientations()
        {
            WriteLogs("GetOrientations started by:" + _userSettings.UserName, true);

            try
            {
                var orientations = _orientationRepository.ListAllOrientations().OrderBy(t => t.English);

                var items = new List<SelectListItem>
                {
                    new SelectListItem() { Value = null, Text = "Choose One...", Selected = true }
                };

                foreach (var orientation in orientations)
                {
                    if (orientation.YearId == _userSettings.YearId)
                        items.Add(new SelectListItem() { Value = orientation.Id.ToString(), Text = orientation.English });
                }

                return items;
            }
            catch (Exception ex)
            {
                WriteLogs("GetOrientations failed:" + ex.Message, false);

                var vm = new List<SelectListItem>();

                return vm;
            }
        }

        public IEnumerable<SelectListItem> GetLookups()
        {
            WriteLogs("GetLookups started by:" + _userSettings.UserName, true);

            try
            {
                var lookups = _lookupRepository.ListAllLookups().OrderBy(t => t.LookupName);

                var items = new List<SelectListItem>
                {
                    new SelectListItem() { Value = null, Text = "Choose One...", Selected = true }
                };

                foreach (var lookup in lookups)
                {
                    if (lookup.YearId == _userSettings.YearId)
                        items.Add(new SelectListItem() { Value = lookup.Id.ToString(), Text = lookup.LookupName });
                }

                return items;
            }
            catch (Exception ex)
            {
                WriteLogs("GetLookups failed:" + ex.Message, false);

                var vm = new List<SelectListItem>();

                return vm;
            }
        }

        public IEnumerable<SelectListItem> GetEntities()
        {

            WriteLogs("GetEntities started by:" + _userSettings.UserName, true);

            try
            {
                var items = new List<SelectListItem>
                {
                    new SelectListItem() { Value = null, Text = "Choose One...", Selected = true },
                    new SelectListItem() { Value = "01", Text = "Demographics" },
                    new SelectListItem() { Value = "02", Text = "Section A" },
                    new SelectListItem() { Value = "03", Text = "Section B" },
                    new SelectListItem() { Value = "04", Text = "Section C" },
                    new SelectListItem() { Value = "05", Text = "Section D" },
                    new SelectListItem() { Value = "06", Text = "Section E" },
                    new SelectListItem() { Value = "07", Text = "Teacher FeedBack" }
                };
                return items;
            }
            catch (Exception ex)
            {
                WriteLogs("GetEntities failed:" + ex.Message, false);

                var vm = new List<SelectListItem>();

                return vm;
            }
        }

        public async Task<IEnumerable<SelectListItem>> GetFields(string entityname)
        {

            WriteLogs("GetFields started by:" + _userSettings.UserName, true);

            try
            {
                var fields = await Task.FromResult(_dbContext.QuestionnairesConfigurations.Where(t => t.YearId == _userSettings.YearId && t.EntityName == entityname && !string.IsNullOrEmpty(t.EntityField)).OrderBy(p => p.EntityField).ToList());

                switch (_userSettings.Province)
                {
                    case "Alberta":
                        fields = fields.Where(p => p.Alberta == true).ToList();
                        break;
                    case "BritishColumbia":
                        fields = fields.Where(p => p.BritishColumbia == true).ToList();
                        break;
                    case "Manitoba":
                        fields = fields.Where(p => p.Manitoba == true).ToList();
                        break;
                    case "NewBrunswick":
                        fields = fields.Where(p => p.NewBrunswick == true).ToList();
                        break;
                    case "NewfoundlandandLabrador":
                        fields = fields.Where(p => p.NewfoundlandandLabrador == true).ToList();
                        break;
                    case "NovaScotia":
                        fields = fields.Where(p => p.NovaScotia == true).ToList();
                        break;
                    case "Nunavut":
                        fields = fields.Where(p => p.Nunavut == true).ToList();
                        break;
                    case "Ontario":
                        fields = fields.Where(p => p.Ontario == true).ToList();
                        break;
                    case "PrinceEdwardIsland":
                        fields = fields.Where(p => p.PrinceEdwardIsland == true).ToList();
                        break;
                    case "Quebec":
                        fields = fields.Where(p => p.Quebec == true).ToList();
                        break;
                    case "Saskatchewan":
                        fields = fields.Where(p => p.Saskatchewan == true).ToList();
                        break;
                    case "YukonTerritory":
                        fields = fields.Where(p => p.YukonTerritory == true).ToList();
                        break;
                    case "NorthwestTerritories":
                        fields = fields.Where(p => p.NorthwestTerritories == true).ToList();
                        break;
                    case "NewYork":
                        fields = fields.Where(p => p.NewYork == true).ToList();
                        break;
                }

                var items = new List<SelectListItem>
                {
                    new SelectListItem() { Value = null, Text = "Choose One...", Selected = true }
                };

                foreach (var field in fields)
                {
                    items.Add(new SelectListItem() { Value = field.Id.ToString(), Text = field.EntityField });
                }

                return items;
            }
            catch (Exception ex)
            {
                WriteLogs("GetFields failed:" + ex.Message, false);

                var vm = new List<SelectListItem>();

                return vm;
            }
        }

        public async Task SaveUserSessions(string fieldname, string fieldvalue, string userid)
        {
            WriteLogs("SaveUserSessions started by:" + _userSettings.UserName, true);

            try
            {
                var usersession = await Task.FromResult(_dbContext.UserSessions.Where(s => s.FieldName == fieldname && s.UserID == userid).FirstOrDefault());

                if(usersession != null)
                {
                    usersession.FieldValue = fieldvalue;
                    await _usersessionsRepository.UpdateAsync(usersession);
                }
                else
                {
                    var session = new UserSessions();
                    session.UserID = userid;
                    session.FieldName = fieldname;
                    session.FieldValue = fieldvalue;
                    session.CreatedDate = DateTime.Now;
                    session.CreatedBy = _userSettings.UserName;
                    session.ModifiedDate = DateTime.Now;
                    session.ModifiedBy = _userSettings.UserName;

                    await _usersessionsRepository.AddAsync(session);
                }
            }
            catch (Exception ex)
            {
                WriteLogs("SaveUserSessions failed:" + ex.Message, false);                
            }
        }

        public async Task DeleteUserSessions( string userid)
        {
            WriteLogs("DeleteUserSessions started by:" + _userSettings.UserName, true);

            try
            {
                var usersessions = await Task.FromResult(_dbContext.UserSessions.Where(s => s.UserID == userid).ToList());

                if (usersessions != null && usersessions.Count > 0)
                {
                    foreach(var session in usersessions)
                    {
                        await _usersessionsRepository.DeleteAsync(session);
                    }
                }
            }
            catch (Exception ex)
            {
                WriteLogs("DeleteUserSessions failed:" + ex.Message, false);
            }
        }

        public void InitializeUserSettings(string username)
        {

            if (string.IsNullOrWhiteSpace(username))
                return;

            // 1) Load the user (Identity DB) - no tracking
            var user = _userManager.Users.AsNoTracking()
                .FirstOrDefault(u => u.NormalizedUserName == _userManager.NormalizeName(username));

            if (user == null)
                return;

            // 2) Get role name in ONE query (join UserRoles -> Roles)
            var roleName =
                (from ur in _identityContext.UserRoles.AsNoTracking()
                 join r in _identityContext.Roles.AsNoTracking() on ur.RoleId equals r.Id
                 where ur.UserId == user.Id
                 select r.Name)
                .FirstOrDefault();

            // 3) Determine YearId from cached config (SystemConfigurations -> Years)
            var yearId = GetYearIdCached();

            // 4) Load HasTestData session setting (no tracking)
            var hasTestDataValue = _dbContext.UserSessions
                .AsNoTracking()
                .Where(s => s.FieldName == "HasTestData" && s.UserID == user.Id)
                .Select(s => s.FieldValue)
                .FirstOrDefault();

            var hasTestData = false;
            if (!string.IsNullOrWhiteSpace(hasTestDataValue))
                bool.TryParse(hasTestDataValue, out hasTestData);

            // 5) Initialize UserSettings (no DB calls here)
            _userSettings.YearId = yearId;
            _userSettings.UserName = user.UserName;
            _userSettings.IsAuthenticated = true;
            _userSettings.UserID = user.Id;
            _userSettings.FirstName = user.FirstName;
            _userSettings.LastName = user.LastName;

            _userSettings.IsAdmin = false;
            _userSettings.IsCoordinator = false;
            _userSettings.IsTeacher = false;

            _userSettings.QuestionsCompleted = 0;
            _userSettings.QuestionsRequired = 0;
            _userSettings.QuestionsTotal = 0;

            _userSettings.Language = string.IsNullOrWhiteSpace(user.Language) ? "English" : user.Language;
            _userSettings.HasTestData = hasTestData;

            // 6) Branch by role (minimize DB work)
            if (string.Equals(roleName, "Teacher", StringComparison.OrdinalIgnoreCase))
            {
                // Pull ONLY what you need: TeacherId + Province name in one query
                var teacherInfo = _dbContext.Teachers
                    .AsNoTracking()
                    .Where(t => t.UserId == user.Id && t.YearId == yearId)
                    .Select(t => new
                    {
                        TeacherId = t.Id,
                        ProvinceEnglish = t.School.Province.English
                    })
                    .FirstOrDefault();

                if (teacherInfo != null)
                {
                    _userSettings.IsTeacher = true;
                    _userSettings.TeacherId = teacherInfo.TeacherId;

                    // Maintain your existing normalization (remove spaces)
                    _userSettings.Province = (teacherInfo.ProvinceEnglish ?? "")
                        .Replace(" ", "");
                }
            }
            else if (string.Equals(roleName, "Administrator", StringComparison.OrdinalIgnoreCase))
            {
                _userSettings.IsAdmin = true;

                // ProvinceID can be null; handle safely to avoid the "WHERE 0=1" query
                if (user.ProvinceID.HasValue)
                {
                    var provinceName = _dbContext.Provinces
                        .AsNoTracking()
                        .Where(p => p.Id == user.ProvinceID.Value)
                        .Select(p => p.English)
                        .FirstOrDefault();

                    _userSettings.Province = (provinceName ?? "").Replace(" ", "");
                }
                else
                {
                    _userSettings.Province = string.Empty;
                }
            }
            else
            {
                _userSettings.IsCoordinator = true;

                // If coordinators also need province, you can optionally populate it here.
                // Otherwise leave as-is.
                if (user.ProvinceID.HasValue)
                {
                    var provinceName = _dbContext.Provinces
                        .AsNoTracking()
                        .Where(p => p.Id == user.ProvinceID.Value)
                        .Select(p => p.English)
                        .FirstOrDefault();

                    _userSettings.Province = (provinceName ?? "").Replace(" ", "");
                }
                else
                {
                    _userSettings.Province = string.Empty;
                }
            }

            
        }

        public string GeneratePassword(int id)
        {
            //TODO - with students moving the reset pwd needs to be smarter - could be the wrong ID
            var password = string.Empty;

            var teacher = _dbContext.Teachers.Where(p => p.Id == id && p.YearId == _userSettings.YearId).FirstOrDefault();

            var child = _dbContext.Children.Where(p => p.TeacherId == teacher.Id).FirstOrDefault();
            password = child.Ediid.Substring(4, 8);

            return password;
        }

        public async Task ResetPassword(int id)
        {
            var teacher = _dbContext.Teachers.Where(p => p.Id == id && p.YearId == _userSettings.YearId).FirstOrDefault();

            var password = GeneratePassword(id);

            var _account = await _accountRepository.GetByIdAsync(teacher.UserId);

            var newPassword = _userManager.PasswordHasher.HashPassword(_account, password);
            _account.PasswordHash = newPassword;

            await _userManager.UpdateAsync(_account);
        }

        public void WriteLogs(string message, bool isinfo)
        {
            if(isinfo)
            {
                if (EDIAppSettings.LogInformation)
                {
                    // don't log info messages
                    //Log.Information(message);
                }
            }
            else
            {
                if (EDIAppSettings.LogError)
                {
                    Log.Error(message);
                }
            }
        }
        public async Task ClearQueue()
        {
            WriteLogs("ClearQueue started by:" + _userSettings.UserName, true);

            try
            {
                var queues = await Task.FromResult(_dbContext.FileImports.Where(s => s.FileImportStatusId != (int)Enumerations.FileImportStatus.Processed).ToList());

                if (queues != null && queues.Count > 0)
                {
                    foreach (var queueu in queues)
                    {
                        await _fileImportRepository.DeleteAsync(queueu);
                    }
                }
            }
            catch (Exception ex)
            {
                WriteLogs("ClearQueue failed:" + ex.Message, false);
            }
        }
        public async Task UpdatePercentComplete(int ChildId, byte IsTest)
        {
            try
            {
                //var id = new SqlParameter("id", 1);

                //var tmp = 1;
                //var tmp2 = 6;
                //var tmp3 = 0;

                await _dbContext.Database
                  .ExecuteSqlRawAsync($"EXECUTE UpdateChildPercentComplete {ChildId}, {IsTest}");
            }
            catch (Exception ex)
            {

            }

        }

        //public async Task<IEnumerable<SelectListItem>> GetReportTypes()
        //{

        //    WriteLogs("GetReportTypes started by:" + _userSettings.UserName, true);

        //    try
        //    {
        //        ////var sites = _siteRepository.ListAllSites().OrderBy(t => t.SiteNumber);

        //        //var items = new List<SelectListItem>
        //        //{
        //        //    new SelectListItem() { Value = null, Text = "Choose One...", Selected = true }
        //        //};

        //        //items.Add(new SelectListItem() { Value = "1", Text = "Students" });
        //        //items.Add(new SelectListItem() { Value = "2", Text = "Teachers" });
        //        //items.Add(new SelectListItem() { Value = "3", Text = "Schools" });
        //        //items.Add(new SelectListItem() { Value = "4", Text = "Sites" });
        //        SqlConnection conn = new SqlConnection(ConnectionStrings.ServiceConnection());
        //        conn.Open();
        //        {
        //            // create the command object
        //            SqlCommand sqlComm = new SqlCommand("[Reports].[GetChildrenBySite]", conn);

        //            // Add Parameters
        //            sqlComm.Parameters.AddWithValue("@SiteId", 1);

        //            sqlComm.CommandType = CommandType.StoredProcedure;

        //            SqlDataReader reader = sqlComm.ExecuteReader();

        //            while (reader.Read())
        //            {
        //                var obj = SqlDataReaderToExpando(reader);
        //                ReportData.Add(obj);
        //            }

        //            reader.Close();
        //            conn.Close();
        //        }

        //        return items;
        //    }
        //    catch (Exception ex)
        //    {
        //        WriteLogs("GetReportTypes failed:" + ex.Message, false);

        //        var vm = new List<SelectListItem>();

        //        return vm;
        //    }
        //}
    }
}
