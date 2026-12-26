using EDI.ApplicationCore.Entities;
using EDI.ApplicationCore.Interfaces;
using EDI.ApplicationCore.Specifications;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using System;
using System.Threading.Tasks;
using Ardalis.GuardClauses;
using EDI.Web.Models;
using EDI.Web.Interfaces;

using Serilog;
using EDI.Web.Lib;
using EDI.Web.Extensions;
using EDI.Infrastructure.Identity;
using EDI.Infrastructure.Interfaces;
using EDI.Infrastructure.Data;
using System.Linq;
using System.Linq.Dynamic.Core;
using NuGet.DependencyResolver;

namespace EDI.Web.Services
{
    public class TeacherService : ITeacherService
    {
        private readonly ILogger<TeacherService> _logger;
        private readonly IAsyncRepository<Teacher> _teacherRepository;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly AuthenticationStateProvider _authenticationStateProvider;
        private EDIAppSettings EDIppSettings { get; set; }
        private readonly IAsyncIdentityRepository _accountRepository;
        private readonly IAsyncRepository<QuestionnairesDataTeacherProfile> _profileRepository;
        private IHostEnvironment _hostingEnvironment;
        //private readonly ServiceContext _dbContext;
        private readonly IDbContextFactory<ServiceContext> _dbFactory;
        private readonly AppIdentityDbContext _identityContext;
        private readonly UserManager<EDIApplicationUser> _userManager;
        private UserSettings _userSettings { get; set; }

        private const int TOKEN_REPLACEMENT_IN_SECONDS = 10 * 60;
        private static string AccessToken { get; set; }
        private static int expiresIn;
        private readonly ISharedService _sharedService;

        public TeacherService(
            UserManager<EDIApplicationUser> userManager,
            ILoggerFactory loggerFactory,
            IAsyncRepository<Teacher> teacherRepository,
            IAsyncIdentityRepository accountRepository,
            IAsyncRepository<QuestionnairesDataTeacherProfile> profileRepository,
            IHostEnvironment hostingEnvironment,
            IHttpContextAccessor httpContextAccessor,
            AuthenticationStateProvider authenticationStateProvider,
            //ServiceContext dbContext,
            IDbContextFactory<ServiceContext> dbFactory,
            AppIdentityDbContext identityContext,
            ISharedService sharedService,
            UserSettings UserSettings,
            IOptions<EDIAppSettings> settings)
        {
            _logger = loggerFactory.CreateLogger<TeacherService>();
            _httpContextAccessor = httpContextAccessor;
            _teacherRepository = teacherRepository;
            _accountRepository = accountRepository;
            _profileRepository = profileRepository;
            _hostingEnvironment = hostingEnvironment;
            _userManager = userManager;
            //_dbContext = dbContext;
            _dbFactory = dbFactory;
            _identityContext = identityContext;
            _authenticationStateProvider = authenticationStateProvider;
            _sharedService = sharedService;
            _userSettings = UserSettings;
            EDIppSettings = settings.Value;
        }

        public async Task DeleteTeacherAsync(int Id)
        {
            
            _sharedService.WriteLogs("DeleteTeacherAsync started by:" + _userSettings.UserName, true);

            try
            {
                var teacher = await _teacherRepository.GetByIdAsync(Id);

                Guard.Against.NullTeacher(Id, teacher);

                await _teacherRepository.DeleteAsync(teacher);
            }
            catch (Exception ex)
            {
                _sharedService.WriteLogs("DeleteTeacherAsync failed:" + ex.Message, false);
            }
        }

        public async Task UnlockTeacherAsync(int id)
        {
            _sharedService.WriteLogs("UnlockTeacherAsync started by:" + _userSettings.UserName, true);

            try
            {
                var teacher = await _teacherRepository.GetByIdAsync(id);

                Guard.Against.NullTeacher(id, teacher);

                //var teacherprofile = _dbContext.QuestionnairesDataTeacherProfiles.Where(p => p.TeacherId == _teacher.Id && p.YearId == _userSettings.YearId).FirstOrDefault();

                //var teacherstatus = _dbContext.TeacherStatuses.Where(p => p.English == "In Progress").FirstOrDefault();

                //if(teacherprofile.IsComplete)
                //    teacherstatus = _dbContext.TeacherStatuses.Where(p => p.English == "Complete").FirstOrDefault();

                //_teacher.TeacherStatusId = teacherstatus.Id;
                //_teacher.ModifiedDate = DateTime.Now;
                //_teacher.ModifiedBy = _userSettings.UserName;

                //await _teacherRepository.UpdateAsync(_teacher);

                await using var ctx = await _dbFactory.CreateDbContextAsync();

                // Read profile completion (no tracking)
                var profileIsComplete = await ctx.QuestionnairesDataTeacherProfiles
                .AsNoTracking()
                    .Where(p => p.TeacherId == teacher.Id && p.YearId == _userSettings.YearId)
                    .Select(p => (bool?)p.IsComplete)
                    .FirstOrDefaultAsync() ?? false;

                // Pick status based on completion
                var desiredStatusEnglish = profileIsComplete ? "Complete" : "In Progress";

                var statusId = await ctx.TeacherStatuses
                    .AsNoTracking()
                    .Where(s => s.English == desiredStatusEnglish)
                    .Select(s => s.Id)
                    .FirstOrDefaultAsync();

                if (statusId == 0)
                    throw new InvalidOperationException($"TeacherStatus '{desiredStatusEnglish}' not found.");

                teacher.TeacherStatusId = statusId;
                teacher.ModifiedDate = DateTime.Now;
                teacher.ModifiedBy = _userSettings.UserName;

                await _teacherRepository.UpdateAsync(teacher);

            }
            catch (Exception ex)
            {
                _sharedService.WriteLogs("UnlockTeacherAsync failed:" + ex.Message, false);
            }
        }


        public async Task UpdateTeacherAsync(TeacherItemViewModel teacherVm)
        {
            _sharedService.WriteLogs("UpdateTeacherAsync started by:" + _userSettings.UserName, true);

            try
            {
                var teacher = await _teacherRepository.GetByIdAsync(teacherVm.Id);
                Guard.Against.NullTeacher(teacherVm.Id, teacher);

                // Normalize for comparison
                var newEmail = (teacherVm.Email ?? "").Trim();
                var oldEmail = (teacher.Email ?? "").Trim();

                // 1) If email changed, update Identity user first
                if (!string.Equals(oldEmail, newEmail, StringComparison.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrWhiteSpace(teacher.UserId))
                        throw new InvalidOperationException("Teacher.UserId is missing; cannot update identity user email.");

                    // Load identity user using UserManager
                    var user = await _userManager.FindByIdAsync(teacher.UserId);
                    if (user == null)
                        throw new InvalidOperationException("Identity user not found for this teacher.");

                    // Optional: check if email already exists for another user
                    var existingByEmail = await _userManager.FindByEmailAsync(newEmail);
                    if (existingByEmail != null && existingByEmail.Id != user.Id)
                        throw new InvalidOperationException("That email is already in use by another account.");

                    // Update email + username (your app uses email as username)
                    var setEmailResult = await _userManager.SetEmailAsync(user, newEmail);
                    if (!setEmailResult.Succeeded)
                        throw new InvalidOperationException("Failed to update identity email: " +
                            string.Join("; ", setEmailResult.Errors.Select(e => e.Description)));

                    var setUserNameResult = await _userManager.SetUserNameAsync(user, newEmail);
                    if (!setUserNameResult.Succeeded)
                        throw new InvalidOperationException("Failed to update identity username: " +
                            string.Join("; ", setUserNameResult.Errors.Select(e => e.Description)));

                    // Optional but often good practice when changing identity fields
                    // This forces revalidation of auth cookies/tokens if applicable
                    await _userManager.UpdateSecurityStampAsync(user);
                }

                // 2) Update teacher row in Service DB
                teacher.TeacherNumber = teacherVm.TeacherNumber;
                teacher.SchoolId = teacherVm.SchoolId.Value;
                teacher.YearId = teacherVm.YearId;
                teacher.TeacherName = teacherVm.TeacherName;
                teacher.Email = newEmail; // use normalized
                teacher.PhoneNumber = teacherVm.PhoneNumber;
                teacher.TeacherStatusId = teacherVm.TeacherStatusId;
                teacher.ModifiedDate = DateTime.Now;
                teacher.ModifiedBy = _userSettings.UserName;

                await _teacherRepository.UpdateAsync(teacher);
            }
            catch (Exception ex)
            {
                _sharedService.WriteLogs("UpdateTeacherAsync failed:" + ex, false);
                throw; // strongly recommend rethrowing so UI can show the real error
            }
        }

        public async Task<int> CreateTeacherAsync(TeacherItemViewModel teacherVM)
        {
            
            _sharedService.WriteLogs("CreateTeacherAsync started by:" + _userSettings.UserName, true);

            try
            {

                // 1) Ensure Identity user exists
                var user = await _userManager.FindByNameAsync(teacherVM.Email);
                if (user == null)
                {
                    var (first, last) = SplitName(teacherVM.TeacherName);

                    user = new EDIApplicationUser
                    {
                        UserName = teacherVM.Email,
                        Email = teacherVM.Email,
                        FirstName = first,
                        LastName = last
                    };

                    var createResult = await _userManager.CreateAsync(user);
                    if (!createResult.Succeeded)
                        throw new InvalidOperationException("Failed to create user: " + string.Join("; ", createResult.Errors.Select(e => e.Description)));

                    await _userManager.AddToRoleAsync(user, "Teacher");
                }

                // 2) Create Teacher entity
                var teacher = new Teacher
                {
                    UserId = user.Id,
                    TeacherNumber = teacherVM.TeacherNumber,
                    SchoolId = teacherVM.SchoolId.Value,
                    YearId = teacherVM.YearId,
                    TeacherName = teacherVM.TeacherName,
                    Email = teacherVM.Email,
                    PhoneNumber = teacherVM.PhoneNumber,
                    TeacherStatusId = teacherVM.TeacherStatusId,
                    CreatedDate = DateTime.Now,
                    CreatedBy = _userSettings.UserName,
                    ModifiedDate = DateTime.Now,
                    ModifiedBy = _userSettings.UserName
                };

                await _teacherRepository.AddAsync(teacher);


                // 3) Determine province flag and questionnaire for Teacher Feedback
                await using var ctx = await _dbFactory.CreateDbContextAsync();

                var provinceEnglishNoSpaces = await ctx.Schools
                    .AsNoTracking()
                    .Where(s => s.Id == teacher.SchoolId)
                    .Select(s => s.Province.English.Replace(" ", ""))
                    .FirstOrDefaultAsync();

                if (string.IsNullOrWhiteSpace(provinceEnglishNoSpaces))
                    throw new InvalidOperationException("Could not resolve province for teacher's school.");

                // Replace Dynamic LINQ with EF.Property<bool?>
                var questionnaireId = await ctx.Questionnaires
                    .AsNoTracking()
                    .Where(q => q.YearId == teacher.YearId &&
                                q.QuestionnaireName == "Teacher Feedback" &&
                                EF.Property<bool?>(q, provinceEnglishNoSpaces) == true)
                    .Select(q => q.Id)
                    .FirstOrDefaultAsync();

                if (questionnaireId == 0)
                    throw new InvalidOperationException("Teacher Feedback questionnaire not found for province/year.");

                // 4) Create teacher profile row
                var profile = new QuestionnairesDataTeacherProfile
                {
                    TeacherId = teacher.Id,
                    YearId = teacher.YearId,
                    QuestionnaireId = questionnaireId,
                    CreatedDate = DateTime.Now,
                    CreatedBy = _userSettings.UserName,
                    ModifiedDate = DateTime.Now,
                    ModifiedBy = _userSettings.UserName
                };

                await _profileRepository.AddAsync(profile);

                return teacher.Id;
            }
            catch (Exception ex)
            {
                _sharedService.WriteLogs("CreateTeacherAsync failed: " + ex, false);
                return 0;
            }
        }


        private static (string first, string last) SplitName(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                return ("", "");

            var parts = fullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 1) return (parts[0], "");
            return (parts[0], string.Join(' ', parts.Skip(1)));
        }

        public async Task<TeacherItemViewModel> GetTeacherItem(int teacherId)
        {
            
            _sharedService.WriteLogs("GetTeacherItem started by:" + _userSettings.UserName, true);


            try
            {
                await using var ctx = await _dbFactory.CreateDbContextAsync();

                var vm = await ctx.Teachers
                    .AsNoTracking()
                    .Where(t => t.Id == teacherId)
                    .Select(t => new TeacherItemViewModel
                    {
                        Id = t.Id,
                        UserId = t.UserId,
                        TeacherNumber = t.TeacherNumber,
                        SchoolId = t.SchoolId,
                        SiteId = t.School.SiteId,
                        YearId = t.YearId,
                        TeacherName = t.TeacherName,
                        Email = t.Email,
                        PhoneNumber = t.PhoneNumber,
                        TeacherStatusId = t.TeacherStatusId,
                        CreatedDate = t.CreatedDate,
                        CreatedBy = t.CreatedBy,
                        ModifiedDate = t.ModifiedDate,
                        ModifiedBy = t.ModifiedBy
                    })
                    .FirstOrDefaultAsync();

                if (vm == null)
                    throw new InvalidOperationException("Teacher not found.");

                return vm;
            }
            catch (Exception ex)
            {
                _sharedService.WriteLogs("GetTeacherItem failed: " + ex, false);
                return new TeacherItemViewModel();
            }
        }


        public async Task<int> GetDuplicateCount(int schoolid, string teachernumber, int yearid)
        {
            
            _sharedService.WriteLogs("GetDuplicateCount started by:" + _userSettings.UserName, true);

            try
            {
                var filterSpecification = new TeacherFilterSpecification(schoolid, yearid, teachernumber);

                var totalItems = await _teacherRepository.CountAsync(filterSpecification);

                return totalItems;
            }
            catch (Exception ex)
            {
                _sharedService.WriteLogs("GetDuplicateCount failed:" + ex.Message, false);
                return -1;
            }
        }

        public async Task<int> GetDuplicateCount(int schoolid, string teachernumber, int id, int yearid)
        {
            
            _sharedService.WriteLogs("GetDuplicateCount started by:" + _userSettings.UserName, true);

            try
            {
                var filterSpecification = new TeacherFilterSpecification(schoolid, yearid, teachernumber, id);

                var totalItems = await _teacherRepository.CountAsync(filterSpecification);

                return totalItems;
            }
            catch (Exception ex)
            {
                _sharedService.WriteLogs("GetDuplicateCount failed:" + ex.Message, false);
                return -1;
            }
        }

        public async Task<int> GetDuplicateCount(string teachername, string email, int yearid)
        {
            
            _sharedService.WriteLogs("GetDuplicateCount started by:" + _userSettings.UserName, true);

            try
            {
                var filterSpecification = new TeacherFilterSpecification(teachername, yearid, email);

                var totalItems = await _teacherRepository.CountAsync(filterSpecification);

                return totalItems;
            }
            catch (Exception ex)
            {
                _sharedService.WriteLogs("GetDuplicateCount failed:" + ex.Message, false);
                return -1;
            }
        }

        public async Task<int> GetDuplicateCount(string teachername, string email, int id, int yearid)
        {
            
            _sharedService.WriteLogs("GetDuplicateCount started by:" + _userSettings.UserName, true);

            try
            {
                var filterSpecification = new TeacherFilterSpecification(teachername, yearid, email, id);

                var totalItems = await _teacherRepository.CountAsync(filterSpecification);

                return totalItems;
            }
            catch (Exception ex)
            {
                _sharedService.WriteLogs("GetDuplicateCount failed:" + ex.Message, false);
                return -1;
            }
        }

        public async Task<int> GetCompletedQuestionsAsync(int teacherId)
        {

            _sharedService.WriteLogs("GetCompletedQuestions started by:" + _userSettings.UserName, true);

            try
            {
                await using var ctx = await _dbFactory.CreateDbContextAsync();

                return await ctx.QuestionnairesDataTeacherProfiles
                    .AsNoTracking()
                    .Where(p => p.TeacherId == teacherId && p.YearId == _userSettings.YearId)
                    .Select(p => (int?)p.CompletedQuestions)
                    .FirstOrDefaultAsync() ?? 0;
            }
            catch (Exception ex)
            {
                _sharedService.WriteLogs("GetCompletedQuestionsAsync failed: " + ex, false);
                return -1;
            }

        }

        public async Task <int> GetRequiredQuestionsAsync(int teacherId)
        {

            _sharedService.WriteLogs("GetRequiredQuestions started by:" + _userSettings.UserName, true);

            try
            {
                await using var ctx = await _dbFactory.CreateDbContextAsync();

                return await ctx.QuestionnairesDataTeacherProfiles
                    .AsNoTracking()
                    .Where(p => p.TeacherId == teacherId && p.YearId == _userSettings.YearId)
                    .Select(p => (int?)p.RequiredQuestions)
                    .FirstOrDefaultAsync() ?? 0;
            }
            catch (Exception ex)
            {
                _sharedService.WriteLogs("GetRequiredQuestionsAsync failed: " + ex, false);
                return -1;
            }

        }
        private int GetRandomNumber(int minimum, int maximum)
        {
            try
            {
                Random rnd = new Random();
                int number = rnd.Next(minimum, maximum);

                return number;
            }
            catch (Exception ex)
            {
                _sharedService.WriteLogs("GetRandomNumber failed:" + ex.Message, false);

                return -1;
            }
        }
    }
}
