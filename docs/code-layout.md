# Code layout

Where everything lives in GritTrack, and the rules for adding more.

## The big picture

Two programs and two test projects:

| Folder | What it is |
| --- | --- |
| `GritTrack/` | The .NET MAUI app (Android emulator is the main target, Windows works too). |
| `GritTrack.Api/` | The ASP.NET Core API the app talks to. JWT login, courses in a JSON file or SQL Server. |
| `GritTrack.App.Tests/` | xUnit tests for the app's non-screen code. They compile the app's real files in, so no emulator. |
| `GritTrack.Api.Tests/` | xUnit tests for the API, the SQL Server code, and the Postman files. |

## The app (`GritTrack/`)

It's MVVM: pages show things, page models decide things, services do the work.

| Folder | What goes here | Example |
| --- | --- | --- |
| `Pages/` | XAML screens. The code behind only sets `BindingContext` (and lifecycle calls like `OnAppearing`). No logic. | `CourseListPage.xaml` |
| `PageModels/` | One per page. Bindable properties and commands. Calls services, never touches the phone directly. | `CourseListPageModel.cs` |
| `Services/` | The real work: GPA math, storage, navigation, theme. Anything a test should reach lives here. | `GpaCalculatorService.cs`, `GpaSimulatorService.cs` |
| `Services/Api/` | Talking to the API: login, the bearer token, reading responses, the course client. | `AuthService.cs`, `ApiCourseRepository.cs` |
| `Services/Offline/` | Offline mode: the saved copy, the waiting list, the sync rules, and keeping each account's files apart. | `AccountCourseRepository.cs`, `OfflineCourseRepository.cs`, `PendingChangeRules.cs` |
| `Services/Photos/` | Camera and gallery. | `PhotoService.cs` |
| `Services/Reminders/` | Due date notifications. The timing math is in `ReminderPlanner` so it can be tested. | `ReminderPlanner.cs` |
| `Models/` | Plain data: `Course`, `Assignment`. | `Course.cs` |
| `Controls/` | Reusable bits of UI used on more than one page. | `ValidatedField.xaml`, `ErrorBanner.xaml` |
| `Utilities/` | XAML converters. | `GpaStatusToColorConverter.cs` |
| `Platforms/` | Startup code for each platform, plus the Android reminder service. | `AndroidReminderService.cs` |
| `Resources/` | Fonts, images, colors and styles (the BluOS look). | `Styles.xaml` |

Everything gets wired up in `MauiProgram.cs` with dependency injection. A page model asks for what it needs in its constructor and the app hands it over.

## The API (`GritTrack.Api/`)

| Folder | What goes here |
| --- | --- |
| `Controllers/` | Thin. Turn HTTP into a service call and the result back into HTTP. No rules here. |
| `Services/` | The rules (like no duplicate course codes), accounts, who is asking (`ICurrentAccount`), and the login token maker. |
| `Repositories/` | Storage behind `ICourseRepository` and `IAccountRepository`, each with a JSON and a SQL Server version. Swapping is one setting. Every course call takes the owner's id. |
| `Data/` | EF Core's `GritTrackDbContext` and the migration runner. |
| `DTOs/` | What goes over the wire, plus the field checks (required, ranges) as attributes. The JSON field names here are a contract with the app and Postman, so don't rename them on one side only. |
| `Configuration/` | Settings classes, the `.env` reader, the SQL connection string builder. |
| `Migrations/` | Made by EF Core. Don't hand edit. |

## House rules

- **No `var`.** Write the real type. `.editorconfig` in the root makes the editor flag it.
- **Full words.** `assignment`, `response`, `index`, `connection`. No single letters, not even in lambdas or loops.
- **Comments.** Every class and public member gets a `/// <summary>`. Longer files are split up with section headers like `// /* ---------- saving ---------- */`. Inline comments say why, in plain words, 1 or 2 lines.
- **Logic goes in a service.** If it isn't about the screen (math, rules, storage, anything the phone does), it goes in `Services/` behind a class or interface and gets injected. Page models can't be tested here, services can.
- **Storage goes behind a repository.** Nothing reads a file or a database except a repository (or a small store like `LocalAssignmentStore`).
- **Phone stuff goes behind an interface.** Camera, files, notifications, network: always a service, never called from a page.
- **New app file a test needs?** Add a `<Compile Include ... />` line for it in `GritTrack.App.Tests.csproj`.
- **Docs with the code.** Every change gets a `docs/CHANGELOG.md` entry, and README or the matching doc gets updated in the same pull request.
- **No long dashes** in docs, comments or PRs.

## Running the checks

```bash
dotnet test GritTrack.App.Tests/GritTrack.App.Tests.csproj
dotnet test GritTrack.Api.Tests/GritTrack.Api.Tests.csproj
```

More on what each test file covers is in [testing.md](testing.md).
