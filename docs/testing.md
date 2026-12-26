# Testing

Two test projects, both plain xUnit. Run everything from the repo folder:

```bash
dotnet test GritTrack.Api.Tests/GritTrack.Api.Tests.csproj
dotnet test GritTrack.App.Tests/GritTrack.App.Tests.csproj
```

`dotnet test GritTrack.slnx` runs both as well, but it also builds the MAUI app, so it needs the MAUI workload installed. The two commands above don't need MAUI at all.

## GritTrack.Api.Tests

Tests for the API and for the files around it.

| Folder / file | What it checks |
| --- | --- |
| `CoursesApiTests.cs` | The courses and login endpoints, boot the real API in memory. |
| `JsonCourseRepositoryTests.cs` | The JSON file repo in a throwaway folder: no file or an empty file gives an empty list, new ids get written to the file, many saves at once never share an id, update and delete on a missing id return false. |
| `AccountsApiTests.cs` | Making an account, signing in, the rules for emails and passwords, too many tries, and that one account can never see, change or delete another one's courses. |
| `JsonAccountRepositoryTests.cs` | `accounts.json`: saving, finding, the same email twice, and a broken file. |
| `PortSettingsTests.cs` | The API port is the same in launchSettings, the app, and the Postman files. |
| `Sql/SqlConnectionStringFactoryTests.cs` | The SQL connection string: defaults, overrides, encryption, and the clear error when the password is missing. |
| `Sql/DotEnvLoaderTests.cs` | The `.env` loader: finds parent folders, skips comments, strips quotes, never beats a real environment variable. |
| `Sql/DatabaseMigrationRunnerTests.cs` | Startup migration retries: how many tries, the wait between them, the warning text, and that the real error shows up on the last try. Nothing sleeps for real. |
| `Sql/MigrationTests.cs` | The migrations and the model, with no database at all. Fails if you change `Course` and forget to add a migration. |
| `Sql/SqlServerIntegrationTests.cs` | The real `SqlCourseRepository` and the real migrations against a real SQL Server, plus an old database from before accounts getting upgraded. |
| `Postman/PostmanFilesTests.cs` | The collection and both environments: valid JSON, no undefined `{{variables}}`, request names that match the status the script checks, no secrets, and the Auth OFF login stand-in password. |

### The real SQL Server tests

`SqlServerIntegrationTests` uses **SQL Server LocalDB** (it comes with Visual Studio). Each run makes a throwaway database named `GritTrackTests_<random>`, migrates it, runs the tests, and deletes it. It uses your Windows login, so no password and no `.env` is needed, and it never touches the `GritTrack` database.

Got a different SQL Server? Put its connection string in the `GRITTRACK_TEST_SQL` environment variable (no database name) and the same tests run there.

No LocalDB on the machine (Mac, Linux, or a Windows box without it)? Those tests show up as **skipped**, not failed, and everything else still runs.

The Podman SQL Server from `compose.yaml` is not used by the tests.

## GritTrack.App.Tests

Tests for the MAUI app's non-visual code: sign in, the bearer token handler, reading API responses, the courses API client, and saving imported assignments on the phone.

The MAUI app only builds for Android and Windows, so a test project can't reference it. Instead `GritTrack.App.Tests.csproj` compiles the app's real source files straight into the test assembly (the `<Compile Include="..\GritTrack\...">` lines). No copies, so the tests always run the code that ships.

`SecureStorage` and `FileSystem.AppDataDirectory` only exist inside a running MAUI app. `Support/MauiStandIns.cs` has same-named stand-ins, and each test gets a fresh fake storage and an empty temporary app data folder (`PhoneStaticsTestBase`).

| File | What it checks |
| --- | --- |
| `AuthServiceTests.cs` | Sign in and sign out, saving and restoring the token, expired tokens, and `RunWriteAsync` (a 401 opens the login page, then the same save runs again). |
| `BearerTokenHandlerTests.cs` | Signed in, every request gets the bearer token (reads and writes). Signed out, everything still goes out with no header. A request for one account never goes out as another. |
| `AccountCourseRepositoryTests.cs` | A shared phone: each account only gets its own saved copy, waiting changes, assignments and starting GPA, and the first person to sign in gets the files from before accounts. |
| `AccountPageModelTests.cs` | The sign in and create account screens: which boxes light up, where you land, and the sign up rules. |
| `CourseListPageModelTests.cs` | The home screen forgets everything on sign out, and a slow load from the last person never shows up for the next one. |
| `ApiResponseReaderTests.cs` | Every status turned into the right exception and message, and bad or empty bodies. |
| `ApiCourseRepositoryTests.cs` | What the app sends to `/api/courses` and how it reads the answer, plus the phone-only assignments. |
| `LocalAssignmentStoreTests.cs` | `local-assignments.json`: saving, surviving a restart, duplicates, deleted courses, and a broken file. Also saving a photo or reminder on an assignment, and moving assignments off a temporary course id. |
| `PendingChangeRulesTests.cs` | The offline waiting list: temporary ids, one entry per course, and what the list shows. |
| `OfflineCourseRepositoryTests.cs` | Offline mode end to end against a fake server: save offline, load the saved copy, sync, the server saying no, syncing twice, discarding an unsynced course, and the saved copy staying right when a refresh fails after a sync. |
| `ReminderPlannerTests.cs` | When a due date reminder goes off and what it says. |
| `AndroidManifestTests.cs` | The Android manifest asks for every permission photos and reminders need, and the old storage ones stop at Android 12. |
| `GpaCalculatorServiceTests.cs` | Letter grades to points, the credit-weighted GPA, blending in a starting GPA, and the PTK status lines. |
| `GpaSimulatorServiceTests.cs` | The what-if simulator math: no sliders = nothing moves, slider scores blend with real points, the real course never changes, and which assignments count as still upcoming. |

### Adding another app file to the tests

If a new file in `GritTrack/` doesn't need the phone, add one `<Compile Include=... Link=... />` line to `GritTrack.App.Tests.csproj`. If it uses another MAUI API, add a same-shaped stand-in to `Support/MauiStandIns.cs` (or `Support/MauiPageStandIns.cs` for page model things).

### What isn't tested

Pages, most page models, and anything that needs a screen or Shell are not covered here. Those still need a run on an emulator or Windows. That's why the what-if math got pulled out of `CourseListPageModel` into `GpaSimulatorService`: now that part is covered.

## CI

`.github/workflows/ci.yml` runs on every pull request and on pushes to `main` and `dev`. It's the same two commands from the top of this page, on Ubuntu:

- `GritTrack.Api.Tests`: the real SQL Server tests show up as skipped (no LocalDB on Linux). That's normal, not a problem.
- `GritTrack.App.Tests`: runs the same as on your machine.
- The MAUI app itself is not built in CI. It needs the MAUI workload and a phone SDK, and pages and page models aren't covered by tests anyway.
- Test results (`.trx` files) are uploaded to the run as `test-results` if you need to dig into a red one.
