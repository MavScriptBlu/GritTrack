# GritTrack

GritTrack is a cross-platform student scheduling and GPA tracking application built with **.NET MAUI** and **C#**. It helps students organize courses and assignments, monitor academic progress, and understand how their current work affects their GPA.

> Developed for the Mobile Application Development class at MSTC.

## Features

- **Course management**
  - Add, edit, view, and remove courses.
  - Track course codes, instructors, credit hours, current letter grades, and grade points.
- **Assignment tracking**
  - Organize assignments by type, including homework, quizzes, tests, projects, readings, and other work.
  - Track due dates, completion status, points, estimated effort, and notes.
  - Identify overdue and upcoming assignments.
- **Assignment photos**
  - Take a photo or pick one from the gallery and attach it to an assignment. It stays on the phone and shows on the assignment later.
- **Offline mode**
  - No server? The course list comes from the copy saved on the phone, and changes wait on a list until you tap **Sync Now**.
- **Due date reminders**
  - A notification at 9 AM the day before an assignment is due (Android). See [docs/final-project.md](docs/final-project.md) for all three.
- **GPA calculation**
  - Calculate a current GPA from tracked courses.
  - Optionally include a starting GPA and completed credits for students who are continuing an existing academic record.
- **Course search**
  - Filter the course list as you type by course name, course code, or instructor.
- **What-if GPA simulator**
  - Pick an expected score for every ungraded assignment (sliders, or one tap to set them all to 100/90/80/70%).
  - See the projected GPA, how far it is from your current GPA, and each class's projected letter grade. See [docs/course-search-and-gpa-simulator.md](docs/course-search-and-gpa-simulator.md).
- **Form validation**
  - Bad boxes get a pink outline and their own message, plus a big error banner by the button. See [docs/validation-ux.md](docs/validation-ux.md).
- **Mid-State Hub**
  - A second tab with quick-launch cards for the MSTC sites (Blackboard, Teams, Jira, Engage, MyApps, MyMSTC).
  - Paste a syllabus schedule (`Title | MM/DD/YYYY | Points`, one per line) and import it as assignments on the course you pick. See [docs/mid-state-hub.md](docs/mid-state-hub.md).
- **Academic status indicators**
  - Classify GPA progress as `Safe`, `Watch`, or `AtRisk`.
  - Dynamically update the application accent color based on GPA status.
- **Cross-platform UI**
  - Built with .NET MAUI and XAML for shared application experiences across supported platforms.
- **Extensible architecture**
  - Uses dependency injection, page models, services, and repository interfaces.
  - Course and GPA storage can be replaced later without rewriting the UI layer.

## API Endpoints

The app's data comes from `GritTrack.Api`. Courses are the main resource. Full setup is in [GritTrack.Api/README.md](GritTrack.Api/README.md).

| Method | URL | What it does | Success | Failure |
| --- | --- | --- | --- | --- |
| GET | /api/courses | List all courses. Add `?grade=B+` to only get one letter grade. | 200 | |
| GET | /api/courses/{id} | Get one course. | 200 | 404 |
| POST | /api/courses | Add a course. | 201 | 400, 401, 409 |
| PUT | /api/courses/{id} | Replace a course's fields. | 200 | 400, 401, 404, 409 |
| DELETE | /api/courses/{id} | Remove a course. | 204 | 401, 404 |
| POST | /api/auth/login | Trade the demo user name and password for a token. | 200 | 400, 401, 404 |

- 400 = a field broke a validation rule.
- 401 = the write needs a login token (only when login is turned on).
- 404 = no course with that id (or login is turned off, for the login call).
- 409 = that course code already belongs to another course.

## Technology Stack

- C#
- .NET 10
- .NET MAUI
- XAML
- MVVM-inspired page models
- `Microsoft.Extensions.DependencyInjection`
- `System.Text.Json`
- ASP.NET Core Web API, EF Core + SQL Server, JWT bearer auth (see `GritTrack.Api`)

## Supported Platforms

The project currently targets the following frameworks:

- Android 21+
- Windows 10.0.17763.0+ (only when you build on Windows)

Support depends on the operating system and workload configuration of the development machine.

## Project Structure

```text
GritTrack/
├── Controls/       # Reusable UI controls
├── Models/         # Course, assignment, and GPA data models
├── PageModels/     # View models and UI command logic
├── Pages/          # XAML application pages
├── Platforms/      # Platform-specific startup and configuration
├── Resources/      # Fonts, images, styles, and app assets
├── Services/       # GPA math, the what-if simulator, repositories, offline sync, photos, reminders
└── Utilities/      # XAML converters
```

The full map (what lives where, and the house rules for adding code) is in [docs/code-layout.md](docs/code-layout.md).

Important application components include:

- `MauiProgram.cs`: configures the MAUI application and dependency injection.
- `AppShell.xaml`: hosts the bottom tab bar (Courses and Mid-State Hub). The Courses tab title comes from `AppShellViewModel`. Pushed pages are registered in `AppShell.xaml.cs` using the names in `Services/Routes.cs`.
- `INavigationService` / `ShellNavigationService`: the only place that talks to `Shell`. Page models call it to navigate and show alerts, so the pages themselves have no navigation code.
- `CourseListPageModel`: manages courses, starting GPA data, GPA recalculation, course search, the what-if simulator panel, and course actions.
- `CourseListPageModelServices`: one bag holding the login, sync, photo and reminder services so `CourseListPageModel` keeps its constructor short.
- `MidStateHubPageModel`: the Mid-State Hub tab: portal links, course picker, and the syllabus importer.
- `ValidatedField` / `ErrorBanner` (in `Controls/`): the shared form box with pink error state and the big error card.
- `SimulatedAssignmentItem`: one upcoming assignment and its expected score in the what-if simulator.
- `GpaCalculatorService`: calculates GPA values and academic status. The PTK lines (3.5 to get in, 3.0 to stay in) live here.
- `GpaSimulatorService`: the what-if simulator math (the real graded points plus the slider scores, per course). Pulled out of the page model so it has its own tests.
- `ICourseRepository`: abstracts course storage.
- `IGpaProfileRepository`: abstracts starting GPA storage.
- `ThemeService`: updates the application theme according to GPA status.

### Navigation (MVVM)

Pages only set their `BindingContext`. Each page model owns its commands, navigates through `INavigationService`, and receives data from Shell through `IQueryAttributable` (`SavedCourse` / `DeletedCourse` on the list, `Course` on the detail page, `EditCourse` on the add/edit page). The add button lives in the top toolbar, and the list shows an empty state and a Try Again error card.

## Quick Commands (`task`)

If you have [Task](https://taskfile.dev) installed, you can use shortcuts instead of full terminal commands:

| Command | Action |
| --- | --- |
| `task dbup` | Start SQL Server in a container |
| `task dbdown` | Stop SQL Server container |
| `task apirun` | Run API (JSON data source, login OFF, no setup needed) |
| `task apirun-auth` | Run API with login ON (needs the secrets below) |
| `task apirun-sql` | Run API (SQL Server data source) |
| `task apirun-noauth` | Run API with login OFF, even if the settings file says on |
| `task api:secrets SIGNING_KEY=... DEMO_PASSWORD=...` | Set your login secrets (you pick the values, nothing is stored in this repo) |
| `task app:run-windows` | Launch MAUI app on Windows |
| `task app:run-android` | Launch MAUI app on Android emulator |
| `task test` | Run all xUnit tests |
| `task postman:on DEMO_PASSWORD=...` | Run Postman collection (Auth ON) |
| `task postman:off` | Run Postman collection (Auth OFF) |

Run `task` or `task --list` to view all tasks.

## Prerequisites

Install the following before building the project:

1. The .NET 10 SDK.
2. Visual Studio 2022 with the **.NET Multi-platform App UI development** workload, or an equivalent .NET MAUI development environment.
3. The platform SDK or emulator required for your target platform.

You can verify the .NET installation with:

```bash
dotnet --version
dotnet workload list
```

## Quick Start (API + database + app)

The short version. Every step is spelled out in [GritTrack.Api/README.md](GritTrack.Api/README.md).

```bash
cp .env.example .env
```

Open `.env` and put in your own SQL Server password, then:

```bash
docker compose up -d
```

```bash
docker compose ps
```

Wait for the container to say **healthy**.

Login is **OFF** in a fresh clone, so the API starts with no more setup and anyone can write. To turn it ON, set the two login secrets (your own values, the key needs 32+ characters), then start the API with `Auth__Enabled=true`:

```bash
cd GritTrack.Api
dotnet user-secrets set "Auth:SigningKey" "<long random text, 32+ characters>"
dotnet user-secrets set "Auth:DemoPassword" "<the password you want for the demo user>"
cd ..
```

Tell the API to use SQL Server: open `GritTrack.Api/appsettings.json` and change `"DataSource": "Json"` to `"DataSource": "SqlServer"`. (Leave it on `Json` and the app still works, it just saves to a file and the container sits there unused.)

Start the API and leave it running (PowerShell shown, on bash use `Auth__Enabled=true dotnet run ...`):

```powershell
$env:Auth__Enabled = "true"; dotnet run --project GritTrack.Api
```

The first log lines should say `Data source: SqlServer` and `Auth: ON`. Skip the `Auth__Enabled` part and it says `Auth: OFF`.

Then run the MAUI app from Visual Studio. No secrets are in git: the SQL password lives in `.env`, the signing key and demo password live in User Secrets.

Run the API tests any time with:

```bash
dotnet test GritTrack.Api.Tests
```

## Getting Started

Clone the repository and move into the project directory:

```bash
git clone https://github.com/MavScriptBlu/GritTrack.git
cd GritTrack
```

Restore dependencies:

```bash
dotnet restore
```

Build the solution:

```bash
dotnet build GritTrack.slnx
```

To run the application, open the solution in Visual Studio, select an available target device or emulator, and start the project. You can also use the .NET CLI with a specific target framework and runtime identifier when your development environment is configured for that platform.

For example, Android builds commonly use a command similar to:

```bash
dotnet build GritTrack/GritTrack.csproj -f net10.0-android
```

**Want the whole thing running (database, API, Windows app, Android emulator, Postman)?** Follow the step by step in [docs/run-it-end-to-end.md](docs/run-it-end-to-end.md). It starts from a fresh Windows machine and uses Podman for SQL Server.

## Using the App

1. Launch GritTrack.
2. Add your current courses, including credits and grade information.
3. Select a course to review or manage its assignments.
4. Add assignments with due dates, types, points, estimated hours, and notes.
5. Mark assignments complete as you finish them.
6. Review the calculated GPA and academic status indicator.
7. If needed, enter your existing GPA and completed credits so GritTrack can calculate a cumulative GPA.

## Data Storage

Courses now live behind the **GritTrack API** (`GritTrack.Api`). The app talks to it over HTTP through `ApiCourseRepository` and never touches SQL Server itself. The API keeps courses in a JSON file or in SQL Server (a setting), and every create, update and delete needs a login token. Browsing is public.

- Start the API first. Setup, secrets, Docker, Postman and troubleshooting are in [GritTrack.Api/README.md](GritTrack.Api/README.md).
- The login token is stored with `SecureStorage`. Trying to add, edit or drop a course while signed out opens the sign in page and then finishes the action.
- The starting GPA (`IGpaProfileRepository`) is still in memory and resets when the app fully restarts.
- Imported assignments are saved on the phone in `local-assignments.json` (`LocalAssignmentStore`, via `ICourseRepository.SaveAssignmentsLocalAsync`) because the API doesn't store them yet.
- Offline mode keeps two more files on the phone: `courses-cache.json` (the last course list from the server) and `pending-changes.json` (changes waiting to sync). `OfflineCourseRepository` sits in front of `ApiCourseRepository` and is what the app gets when it asks for `ICourseRepository`.
- Assignment photos are copied into an `assignment-photos` folder in the app's own storage. Only the file name is saved on the assignment.

## Architecture Notes

GritTrack separates UI, application logic, and storage responsibilities:

- **Pages** provide the XAML-based user interface.
- **Page models** expose bindable properties and commands to the UI.
- **Services** handle GPA calculations, theme updates, and data access abstractions.
- **Repositories** isolate storage details from the rest of the application.
- **Models** represent courses, assignments, and GPA profiles.

This structure makes it easier to add features such as persistent local storage, cloud synchronization, notifications, authentication, or additional academic analytics.

## Development Notes

- The project uses nullable reference types and implicit usings.
- No `var`. `.editorconfig` in the repo root flags it in Visual Studio and VS Code, so the real type always goes on the left.
- Every class and public member has a `/// <summary>`, and longer files are split up with `// /* ---------- section ---------- */` headers.
- XAML source generation is enabled in the project file.
- Custom fonts are included under `GritTrack/Resources/Fonts`.
- Debug logging is enabled through `Microsoft.Extensions.Logging.Debug` in debug builds.

## Testing

There are two xUnit test projects. Run them from the repo folder:

```bash
dotnet test GritTrack.Api.Tests/GritTrack.Api.Tests.csproj
dotnet test GritTrack.App.Tests/GritTrack.App.Tests.csproj
```

- `GritTrack.Api.Tests` covers the API, the SQL Server code and migrations, and the Postman files. The tests that need a real SQL Server use LocalDB and skip themselves if it is not installed.
- `GritTrack.App.Tests` covers the app's sign in, token handling, API client, local assignment storage, offline mode and sync, reminder timing, the GPA math and the what-if simulator. It compiles the app's real source files, so it does not need an emulator.

GitHub runs both of these on every pull request (`.github/workflows/ci.yml`). The MAUI app itself isn't built there.

What each file checks, and how to add to them, is in [docs/testing.md](docs/testing.md).

## Demo Login

The app has one demo account. The user name is `demo`. The password is whatever you set yourself with `dotnet user-secrets set "Auth:DemoPassword" "..."` (see [GritTrack.Api/README.md](GritTrack.Api/README.md)). It is not in the repo on purpose.

## AI Use Note

I used AI on this project, and I can explain every part of the code it touched.

**What I used**

- **Claude (Anthropic)** was my main coding partner. It wrote and reviewed code, tests and docs, and ran the builds and tests.
- **Codex** did a second, separate review on the big final project pull request (#101). It caught three real bugs that are fixed now (see the 2026-11-27 final project entry in [docs/CHANGELOG.md](docs/CHANGELOG.md)).
- **Codacy and Sonar** scanned the pull requests. They caught a `switch` with no `default` and a constructor with too many parameters, both fixed.

**How I ran it**

- I picked Option 1 and the features, and the proposal ([docs/final-project-proposal.md](docs/final-project-proposal.md)) lays out every failure case I wanted handled.
- Work went in as branches and pull requests, and fixes came in as their own small PRs so I could read each one. Nothing merged without me reading it.
- I didn't let one AI check its own work. A second tool reviewed it, and the tests had to pass.
- The rules for this repo (commands, layout, no `var`, update the docs) are in [docs/code-layout.md](docs/code-layout.md).

**What it helped with most**

Offline sync, the photo service, the reminder service, the tests for all three, and the docs.

## Contributing

Contributions and improvements are welcome.

1. Create a feature branch.
2. Make focused changes.
3. Build and test the application on the relevant target platform.
4. Open a pull request with a clear description of the change.

## License

GritTrack is distributed under the MIT License. See [LICENSE.txt](LICENSE.txt) for the full license text.

## Project Links

- [Repository](https://github.com/MavScriptBlu/GritTrack)
- [Issues](https://github.com/MavScriptBlu/GritTrack/issues)
