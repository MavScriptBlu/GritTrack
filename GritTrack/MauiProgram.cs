using GritTrack.PageModels;
using GritTrack.Pages;
using GritTrack.Services;
using GritTrack.Services.Api;
using GritTrack.Services.Offline;
using GritTrack.Services.Photos;
using GritTrack.Services.Reminders;
#if ANDROID
using Plugin.LocalNotification;
#endif
using Microsoft.Extensions.Logging;

namespace GritTrack
{
    /// <summary>
    /// Where the whole app gets put together at startup: fonts, logging, and every
    /// service and page registered so dependency injection can hand them out.
    /// </summary>
    public static class MauiProgram
    {
        // /* ---------- building the app ---------- */

        /// <summary>Builds the app. Every platform's startup code calls this one method.</summary>
        public static MauiApp CreateMauiApp()
        {
            // /* ---------- fonts and logging ---------- */

            MauiAppBuilder builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
#if ANDROID
                .UseLocalNotification()
#endif
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                    fonts.AddFont("Kalam-Bold.ttf", "KalamBold");
                    fonts.AddFont("ArchitectsDaughter-Regular.ttf", "ArchitectsDaughter");
                });

#if DEBUG
            builder.Logging.AddDebug();
#endif
            // /* ---------- GPA math ---------- */

            // no state of its own, just math, so a fresh copy each time costs nothing
            builder.Services.AddTransient<GpaCalculatorService>();

            // the what-if simulator's math, pulled out of the course list page model
            builder.Services.AddTransient<GpaSimulatorService>();

            // /* ---------- login and the API ---------- */

            // courses now come from the GritTrack API. the app never talks to
            // SQL Server itself: it only calls the API over HTTP.
            // BearerTokenHandler adds the login token to every request.

            // keeps imported assignments in a file on the phone until the API can store them
            builder.Services.AddSingleton<LocalAssignmentStore>();

            builder.Services.AddSingleton<IAuthService, AuthService>();
            builder.Services.AddTransient<BearerTokenHandler>();

            // login's client has no bearer handler: it's how you get the token
            builder.Services.AddHttpClient(AuthService.HttpClientName, ConfigureApiClient)
                .ConfigurePrimaryHttpMessageHandler(DevelopmentHttpHandler.Create);

            // the courses client stamps the saved token on every request
            builder.Services.AddHttpClient<ApiCourseRepository>(ConfigureApiClient)
                .ConfigurePrimaryHttpMessageHandler(DevelopmentHttpHandler.Create)
                .AddHttpMessageHandler<BearerTokenHandler>();

            // /* ---------- offline mode ---------- */

            // offline mode sits in front of the API repository. the rest of the
            // app asks for ICourseRepository and gets this one, so nothing else
            // had to change. ISyncService is the same object, for the Sync button
            builder.Services.AddSingleton(services => new OfflineCourseRepository(
                services.GetRequiredService<ApiCourseRepository>(),
                new JsonFile<List<PendingChange>>(Path.Combine(FileSystem.AppDataDirectory, "pending-changes.json")),
                new JsonFile<List<Models.Course>>(Path.Combine(FileSystem.AppDataDirectory, "courses-cache.json")),
                services.GetRequiredService<GpaCalculatorService>().GetGradePoints,
                services.GetRequiredService<LocalAssignmentStore>().MoveCourseAsync,
                services.GetRequiredService<LocalAssignmentStore>().RemoveCourseAsync));
            builder.Services.AddSingleton<ICourseRepository>(services => services.GetRequiredService<OfflineCourseRepository>());
            builder.Services.AddSingleton<ISyncService>(services => services.GetRequiredService<OfflineCourseRepository>());

            // /* ---------- photos, reminders and app-wide services ---------- */

            // camera + gallery, and due date reminders
            builder.Services.AddSingleton<IPhotoService, PhotoService>();
#if ANDROID
            builder.Services.AddSingleton<IReminderService, Platforms.Android.AndroidReminderService>();
#else
            builder.Services.AddSingleton<IReminderService, NoReminderService>();
#endif

            // same idea, for the starting GPA instead of courses
            builder.Services.AddSingleton<IGpaProfileRepository, InMemoryGpaProfileRepository>();

            builder.Services.AddSingleton<IThemeService, ThemeService>();
            builder.Services.AddSingleton<INavigationService, ShellNavigationService>();
            builder.Services.AddSingleton<AppShellViewModel>();
            builder.Services.AddSingleton<AppShell>();

            // /* ---------- pages and their page models ---------- */

            // a new ViewModel + Page each time you navigate to them
            // the course list's side services (login, sync, photos, reminders) in one bag
            builder.Services.AddTransient<CourseListPageModelServices>();
            builder.Services.AddTransient<CourseListPageModel>();
            builder.Services.AddTransient<CourseListPage>();
            builder.Services.AddTransient<CourseDetailPageModel>();
            builder.Services.AddTransient<CourseDetailPage>();
            builder.Services.AddTransient<AddCoursePageModel>();
            builder.Services.AddTransient<AddCoursePage>();
            builder.Services.AddTransient<LoginPageModel>();
            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<MidStateHubPageModel>();
            builder.Services.AddTransient<MidStateHubPage>();

            return builder.Build();
        }

        // /* ---------- helpers ---------- */

        /// <summary>Points an HttpClient at the API (the address depends on the device, see ApiSettings).</summary>
        private static void ConfigureApiClient(HttpClient client)
        {
            client.BaseAddress = new Uri(ApiSettings.BaseAddress);
            client.Timeout = ApiSettings.RequestTimeout;
        }
    }
}
