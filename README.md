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

The app's data comes from `GritTrack.Api`. Courses are the main resource. Setup, settings and the field rules are in [GritTrack.Api/README.md](GritTrack.Api/README.md).

| Method | URL | What it does | Needs login? | Success | Failure |
| --- | --- | --- | --- | --- | --- |
| POST | /api/auth/register | Make an account. You get a token back, so you are signed in right away. | no | 201 | 400, 404, 409, 429 |
| POST | /api/auth/login | Trade your email and password for a token. | no | 200 | 400, 401, 404, 429 |
| GET | /api/courses | List your courses. Add `?grade=B+` to only get one letter grade. | yes | 200 | 401 |
| GET | /api/courses/{id} | Get one of your courses. | yes | 200 | 401, 404 |
| POST | /api/courses | Add a course. | yes | 201 | 400, 401, 409 |
| PUT | /api/courses/{id} | Replace a course's fields. | yes | 200 | 400, 401, 404, 409 |
| DELETE | /api/courses/{id} | Remove a course. | yes | 204 | 401, 404 |

- 400 = a field broke a validation rule. The body is a standard ProblemDetails with an `errors` list.
- 401 = no token, a bad token, or an expired token (or a wrong password on the login call). Only when login is turned on.
- 404 = you don't have a course with that id. Somebody else's course gets the same answer. The two account calls answer 404 when login is turned off.
- 409 = you already have a course with that code, or that email already has an account.
- 429 = too many tries in a row on the account calls. Wait a minute.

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
| `task apirun` | Run API (JSON data source, login ON, no setup needed) |
| `task apirun-auth` | Run API with login ON, even if the settings file says off |
| `task apirun-sql` | Run API (SQL Server data source) |
| `task apirun-noauth` | Run API with login OFF: no accounts, just the courses nobody owns |
| `task api:secrets SIGNING_KEY=...` | Save a signing key so logins survive an API restart (you pick it, nothing is stored in this repo) |
| `task app:run-windows` | Launch MAUI app on Windows |
| `task app:run-android` | Launch MAUI app on Android emulator |
| `task test` | Run all xUnit tests |
| `task postman:on TEST_PASSWORD=...` | Run Postman collection (Auth ON) |
| `task postman:off` | Run Postman collection (Auth OFF) |

Run `task` or `task --list` to view all tasks.

## Getting Started

### What you need

1. The .NET 10 SDK.
2. Visual Studio 2022 with the **.NET Multi-platform App UI development** workload, or another .NET MAUI setup.
3. The Android emulator (or a Windows PC for the Windows build).
4. A container engine for SQL Server (Podman, or Docker Desktop).

Check .NET with:

```bash
dotnet --version
dotnet workload list
```

### Clone it

```bash
git clone https://github.com/MavScriptBlu/GritTrack.git
cd GritTrack
dotnet restore
```

### API + database + app

Every step is spelled out in [GritTrack.Api/README.md](GritTrack.Api/README.md). The short version:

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

Login is **ON**, and a fresh clone needs no setup for it. Until you save a signing key the API makes a new one every time it starts, so everybody has to sign in again after a restart. To stop that, save your own once (32+ characters):

```bash
cd GritTrack.Api
dotnet user-secrets set "Auth:SigningKey" "<long random text, 32+ characters>"
cd ..
```

Tell the API to use SQL Server: open `GritTrack.Api/appsettings.json` and change `"DataSource": "Json"` to `"DataSource": "SqlServer"`. (Leave it on `Json` and the app still works, it just saves to a file and the container sits there unused.)

Start the API and leave it running:

```bash
dotnet run --project GritTrack.Api
```

The first log lines should say `Data source: SqlServer` and `Auth: ON`.

Then run the MAUI app: open `GritTrack.slnx` in Visual Studio, pick the Android emulator (or Windows), and start it. From the command line it's `dotnet build GritTrack/GritTrack.csproj -f net10.0-android`. No secrets are in git: the SQL password lives in `.env`, the signing key lives in User Secrets.

## Using the App

1. Launch GritTrack and make an account (email and a password of 8 or more characters).
2. Add your current courses, including credits and grade information.
3. Select a course to review or manage its assignments.
4. Add assignments with due dates, types, points, estimated hours, and notes.
5. Mark assignments complete as you finish them.
6. Review the calculated GPA and academic status indicator.
7. If needed, enter your existing GPA and completed credits so GritTrack can calculate a cumulative GPA.

## Data Storage

Courses now live behind the **GritTrack API** (`GritTrack.Api`). The app talks to it over HTTP through `ApiCourseRepository` and never touches SQL Server itself. The API keeps courses in a JSON file or in SQL Server (a setting), and every course belongs to one account. You have to be signed in, and you only ever see your own.

- The login token is stored with `SecureStorage`. It lasts a week. If it runs out while you are saving, the sign in page opens and then the save finishes.
- Everything saved on the phone is kept per account in `accounts/<account id>/` (`AccountCourseRepository`), so signing out on a shared phone never shows the next person your courses or grades.
- The starting GPA (`IGpaProfileRepository`) is per account too, but still in memory and resets when the app fully restarts.
- Imported assignments are saved on the phone in `local-assignments.json` (`LocalAssignmentStore`, via `ICourseRepository.SaveAssignmentsLocalAsync`) because the API doesn't store them yet.
- Offline mode keeps two more files on the phone: `courses-cache.json` (the last course list from the server) and `pending-changes.json` (changes waiting to sync). `OfflineCourseRepository` sits in front of `ApiCourseRepository` and is what the app gets when it asks for `ICourseRepository`.
- Assignment photos are copied into an `assignment-photos` folder in the app's own storage. Only the file name is saved on the assignment.

## Testing

There are two xUnit test projects. Run them from the repo folder:

```bash
dotnet test GritTrack.Api.Tests/GritTrack.Api.Tests.csproj
dotnet test GritTrack.App.Tests/GritTrack.App.Tests.csproj
```

GitHub runs both on every pull request (`.github/workflows/ci.yml`). What each file checks is in [docs/testing.md](docs/testing.md).

## Accounts

Tap **Sign In**, then **Create an account**. All it takes is an email and a password. The API only saves a scrambled version of the password, so nobody can read it, me included.

- **Courses from before accounts existed** go to the first account made. Back up your saved courses first, and make your own account before anybody else does (the Postman test account counts).
- **There's no password reset yet.** That needs a way to send email, so save your password somewhere safe.
- **Reminders already set on a phone still go off** after you sign out. They show the assignment, not your grades.

## AI Use Note

I used AI on this project, and I can explain every part of the code it touched.

**What I used**

- **Claude (Anthropic)** was my main coding partner. It reviewed the code, created tests and docs, and ran the builds and tests.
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
