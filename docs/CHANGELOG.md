# Changelog

## 2026-12-26 (real accounts)

The demo login is gone. Everybody makes their own account now, and your courses are only yours.

**Before you update:** back up your saved courses. The first account made gets all the courses from before accounts existed, so make yours first.

### Added

- Create Account page (`CreateAccountPage`) and `POST /api/auth/register`. Email, password, password again. The API only keeps a hash of the password.
- Every course has an owner (`Course.OwnerId`), and there's an `AddAccounts` migration for SQL Server. Two people can both have the same class.
- Each account gets its own folder on the phone (`AccountCourseRepository`), so signing out on a shared phone never shows the next person your courses, grades or waiting changes.
- A sign in card on the course list when nobody's signed in.
- Too many login tries in a minute gets a 429.
- Tests for all of it, on both sides. The SQL Server tests can run on any SQL Server with `GRITTRACK_TEST_SQL`.

### Changed

- Reading courses needs a login now, not just changing them. Before this, anybody who could reach the API could see every course and grade.
- `task apirun` works on a fresh clone with login ON. In Development the API makes a signing key for that run if you haven't saved one. The task and the docs used to say login was OFF, and it wasn't.
- Logins last a week.
- Signing out clears the course list, GPA, simulator and search right away.
- The Postman collection makes its own test account. `demoUserName` and `demoPassword` are `testEmail` and `testPassword` now.
- The sign in page border is butter to peach instead of pink to lavender.

### Fixed

- `Microsoft.Bcl.Cryptography` 10.0.2 has a known high risk security hole and came along with the login and database packages. Pinned to 10.0.16.

### Removed

- The demo user, with `Auth:DemoUserName` and `Auth:DemoPassword`.

### Not done yet

- No password reset, that needs a way to send email.

## 2026-12-23

### Added

- `CLAUDE.md` and `.claude/settings.json`, so Claude follows the house rules in `docs/code-layout.md` and stays out of `.env`. Nothing changed in the app or the API.
- `.gitignore` covers every `.env` file now, not just `.env`. `.env.example` still gets committed.

## 2026-12-09 (doubles out)

Getting the repo ready to hand in. Nothing changed in the app or the API, this is all leftovers and repeats.

### Removed

- `docs/week6-semester-api-part1.md` and `docs/project4-secure-api.md`. They were my cheat sheets and video orders for Week 6 and Project 4. Both are handed in, and everything else in them already lives in `GritTrack.Api/README.md` and `docs/final-project.md`.
- `GritTrack/Platforms/iOS/` and `GritTrack/Platforms/MacCatalyst/`. The app only builds for Android and Windows, so those were never used. They were template leftovers with the same `Program.cs` twice.
- `Resources/Images/dotnet_bot.png` (the template's bot picture, not shown anywhere) and its line in `GritTrack.csproj`, plus `Resources/Raw/AboutAssets.txt` (the template's how-to note).
- `GritTrack.Api/Data/.gitkeep` and its `.gitignore` line. The folder has real code in it now, so it doesn't need a placeholder.
- The empty `<Folder Include>` lines in `GritTrack.csproj`. Those folders all have files.
- The "Demo script" off the end of `GritTrack.Api/README.md`. It was the Project 4 video script.

### Changed

- One endpoint table now, in the root `README.md`, with a "Needs login?" column. `GritTrack.Api/README.md` links to it and keeps the field rules.
- Root `README.md`: Prerequisites, Quick Start and Getting Started were three setup sections saying the same things. Now it's one Getting Started. Architecture Notes and Development Notes are gone since `docs/code-layout.md` already covers both, and Testing points to `docs/testing.md` instead of repeating it.
- `GritTrack.Api/README.md`: "Run the MAUI app" repeated the root README, so it's just the "where the app looks for the API" table now.
- `docs/final-project.md`: the test tables repeated `docs/testing.md`, so that part links there now.
- `Taskfile.yml`: `DATA_PROJECT` and `API_PROJECT` pointed at the same file. It's just `API_PROJECT` now, still passed as both `--project` and `--startup-project` so the EF commands work from the repo root.
- This changelog: the entries are in date order now (some 11-27 and 11-25 ones were mixed in with 11-18), and the Sonar `default` case fix was listed twice under 11-27, so it's once now.
- Fixed a comment in `InMemoryGpaProfileRepository` that still pointed at `InMemoryCourseRepository`, which got deleted on 12-05.

## 2026-12-09 (guides out)

### Removed

- Took my how-to guides out of the repo: `docs/final-project-video-script.md` and `docs/run-it-end-to-end.md`. I keep those for myself now, so the repo is just the app and the docs about the code.
- Cut the "What only a phone can prove" and "Video" parts off the end of `docs/final-project.md` for the same reason.

### Changed

- Took out the links to those guides in `README.md` and `GritTrack.Api/README.md`.
- Put `docs/testing.md` back after all, since it's about the tests, not a how-to for me. Added the missing `JsonCourseRepositoryTests.cs` row and changed Docker to Podman in it.

## 2026-12-09 (app icon)

### Changed

- New app icon. The stock purple .NET one is gone. Now it's a pastel spectrum G on scratch black, with a grade line climbing up out of the open side of the G.
- `appicon.svg` is the background: scratch black, a faint pencil hatch and a soft lavender glow in the middle.
- `appiconfg.svg` is the foreground: the G and the grade line. The art sits a little in from the edges so Android's round and squircle masks don't cut off the arrow.
- `MauiIcon` in `GritTrack.csproj` uses `#0a0a0a` for its color now instead of the template's blue.

## 2026-12-08 (tidy)

### Changed

- Comment wording tidy across the app, the API and the tests.
- The GritTrack part of `.gitignore` is shorter: plain labels on each group.

### Removed

- `AGENTS.md` is off GitHub. The commands, layout and house rules all live in `docs/code-layout.md`, and the README and video script point there now.

## 2026-12-05 (code cleanup and docs)

No new features and nothing changed on screen. This one is all about the code being easier to read and the docs matching it.

### Added

- `.editorconfig` in the root. Visual Studio and VS Code now flag `var` on their own, so "write the real type" isn't just a line in `AGENTS.md` anymore.
- `GritTrack/Services/GpaSimulatorService.cs`: the what-if simulator math (real graded points plus the slider scores, per course) moved out of `CourseListPageModel` into its own service. Page models can't be tested here, services can, so now that math has tests.
- `GpaSimulatorServiceTests.cs`: no sliders = nothing moves, slider scores blend with real points, the real course never changes, which assignments still count as upcoming, and the rounding.
- Two more `GpaCalculatorServiceTests`: blending in a starting GPA, and the PTK status lines.
- `docs/code-layout.md`: the map of what lives where in the app and the API, plus the house rules for adding code.

### Changed

- No `var` anywhere now. The tests and the API had a few hundred left, and they all have their real type.
- `/// <summary>` on every class and public member across the app, the API and the test helpers. Most of them were already there as plain `//` notes, so they kept their wording and just moved into a summary. Longer files got `// /* ---------- section ---------- */` headers so it's easy to jump around.
- The PTK lines (3.5 to get in, 3.0 to stay in) live in `GpaCalculatorService` now, with `GetPtkStatus`. `CourseListPageModel` had its own copy.
- `GpaCalculatorService` loops use full names (`assignment`, `course` instead of `a`, `c`), and the "OPTIMIZATION: O(N)" notes are plain sentences now. `CalculateGpa(courses)` just calls the starting GPA version with zeros, same answer, one copy of the math.
- `CourseListPageModel`: `_sync` and `_navigation` are `_syncService` and `_navigationService`, and the file is split into sections (sign in, course list and search, simulator, GPA card, sync card, starting GPA, and so on).
- Event handlers in `ValidatedField` and `BluOSBottomSheet` call their event argument `eventArguments` instead of `e`.
- Test logins use `"password"` instead of `"pw"`.
- Codacy on PR #116: every regex in `PortSettingsTests` and `PostmanFilesTests` has a 1 second time limit now, and the GPA math checks for `<= 0` instead of an exact `== 0` on decimal numbers. Same answers, the scanner just likes it better.
- Long dashes are out of the code comments, the XAML comments and one error message.
- `README.md`, `AGENTS.md`, `docs/testing.md` and `docs/course-search-and-gpa-simulator.md` point at the new service and the layout doc.

### Removed

- `GritTrack/Services/InMemoryCourseRepository.cs`. Nothing registered it, and the tests have their own fake, so it was just sitting there.

## 2026-12-02 (final project hand-in)

### Added

- `docs/final-project-video-script.md`: the full read-along script for the 5 to 8 minute video, clip by clip, with what to have open on screen and a setup checklist.
- `AGENTS.md` is back, but short and clean this time: what the repo is, the layout, the real build and test commands, and my house rules for AI tools. The old one was mostly pasted chat logs.

### Fixed

- Photo, reminder and done changes on an assignment had no error path for the save to the phone. If writing `local-assignments.json` failed, the command blew up with no message and a new photo was left sitting in the photos folder. `CourseDetailPageModel` now runs every save through `TrySaveAssignmentAsync`, which shows "Couldn't save that on this phone. Try again." and puts things back: the old photo stays and the new copy is deleted, the reminder switch flips back (and a just-scheduled one is cancelled), done flips back. Reminders only get cancelled on the phone once the save sticks.
- The course list had the offline sync card in it twice after a merge. One copy now.
- Codex review on PR #113: the course page hooked into the login service's sign in event every time a course opened and never let go, so every old course page stayed in memory. `CourseDetailPageModel` now has `Activate` and `Deactivate`, and `CourseDetailPage` calls them in `OnAppearing` and `OnDisappearing`, same subscribe-only-while-visible idea as the device features lab.

### Changed

- Brought main's finals day fixes into the final project: GPA and grades hide when signed out, the repo cleanup, the Postman copies in the root are gone.
- Took `var` out of the final project code and its tests (`Services/Offline`, `LocalAssignmentStore`, `ReminderPlanner`, `PhotoService`, `AndroidReminderService`, `CourseDetailPageModel`, and the offline, rules, reminder and fake repository test files). Real types everywhere now.
- README AI Use Note says which tools I used (Claude, Codex, Codacy and Sonar), how I ran them, and points at `AGENTS.md`.
- `docs/final-project.md` points at the video script and lists the save-failure path.

### Removed

- `GritTrack.Tests/`: an older copy of the offline, rules, reminder and GPA tests. The real ones moved into `GritTrack.App.Tests` back on 2026-11-17 (and that copy has 3 more offline tests), but the old folder and its line in `GritTrack.slnx` stuck around, so the same tests ran twice.

## 2026-12-02 (repo cleanup)

No app or API code changed in this one. It's all junk files, the ignore list and `.env.example`.

### Removed

- `desktop.ini`: the little file OneDrive drops in a folder to give it the OneDrive icon. Means nothing to anyone else.
- `GritTrack.iml`: a JetBrains (Rider) project file from the very first commit. It pointed at a build folder and nothing used it.
- `docs/CHANGELOG-ITLaptop15.md` and `docs/mid-state-hub-ITLaptop15.md`: OneDrive "conflict copies" (it tacks the PC name on when two computers edit the same file). Both were older copies of the real docs. Everything in them is already in `CHANGELOG.md` and `mid-state-hub.md`, and the hub copy even called the button "Grab Assignments" when the app says "Parse Assignments".
- `docs/whatif-validation.patch`: a leftover patch file. Its changes (`ErrorBanner`, `ValidatedField` and friends) are already in the code.
- `.github/workflows/post-merge.sh`: a script that was supposed to rebuild the API after a pull. GitHub only runs `.yml` files from that folder so it never ran, and its `cd` pointed it at the wrong folder anyway.
- `GritTrack.Api/.gitignore`: said the same thing as the root `.gitignore`. The root one covers it all now.
- `.vscode/settings.json` is off GitHub. `.gitignore` already said to ignore `.vscode`, but the file got committed before that line was added, so git kept tracking it. Editor settings are per person.

### Changed

- `.gitignore`: cleaned up the bottom part (our own rules). Took out the doubled `bin/`, `obj/` and `.vscode` lines and the `AGENTS.mds` typo, and added `desktop.ini`, `Thumbs.db`, `.DS_Store`, `.idea/`, `*.iml` and the OneDrive conflict copy name. The AI agent lines (`.claude/`, Jules, `.remember/`, `AGENTS.md`) moved out of `.gitignore` into my own `.git/info/exclude`, which only lives on my PC.
- `.env.example` now lists everything the API can read from `.env`: `MSSQL_SA_PASSWORD` and `SQL_PORT` like before, plus `DataSource`, `Database__Server`, `Database__Name` and `Auth__Enabled` as commented out overrides. Placeholders only. The signing key and demo password still live in User Secrets, not `.env`.
- AI agent files are off GitHub: `AGENTS.md` (it had chat logs pasted into it, not real instructions), the four Postman Copilot files in `.github/instructions`, and the Entire CLI hooks (`.github/hooks/entire.json`, `.opencode/plugin/entire.ts`). They're ignored on my PC through `.git/info/exclude` now.
- `PostmanInstructionFilesTests.cs` went with them. It only checked those Copilot instruction files, not anything the app or API does. The Postman collection tests (`PostmanFilesTests.cs`) stay.

### Docs

- `GritTrack.Api/README.md` step 2 mentions the optional overrides in `.env.example`.
- `docs/testing.md` dropped the row for the deleted instruction file tests.

## 2026-12-02 (grade picker warning)

### Fixed

- Build warning `MAUIG2045` on `AddCoursePage.xaml` line 145. The grade pill buttons live in a template where the binding context is just the grade text, so the button found its command by climbing to the `ContentPage` and grabbing `BindingContext.SelectGradeCommand`. The build can't see what type that `BindingContext` is, so it couldn't check the command and fell back to slower runtime guessing. The binding now points `AncestorType` straight at `AddCoursePageModel` and binds `SelectGradeCommand`, same as `CourseListPage` and `MidStateHubPage` already do. Taps still pick the grade, the build just knows what it's talking to now.
- `LocalAssignmentStoreTests.cs` had a pile of `var`s (including `afterRestart` in `GetAsync_PutsTheCourseIdBackOnEachAssignment`). They all have real types now. Checked the test names while I was in there, no duplicates.

## 2026-12-02 (finals day Postman cleanup)

### Fixed

- There were two copies of the Postman collection and both environments: the real ones in `GritTrack.Api/postman/` and old leftovers in the repo root. The root collection was stale. Its schema line got mangled into a markdown link and it was missing the auth-off login fix, so importing that one into Postman made the auth-off Runner go red on the login request (400 instead of the 404 it expects). Deleted the three root copies. Import from `GritTrack.Api/postman/` only, that's the one Newman, the tests and the docs already use.

## 2026-11-27 (fresh clone pass)

### Fixed

- A fresh clone wouldn't start. `appsettings.json` shipped with `Auth:Enabled` on, and with it on the API refuses to boot until the signing key and demo password are in User Secrets. It ships off now, so clone, `docker compose up`, `dotnet run` just works. Turn login on with `Auth__Enabled=true` after setting the secrets. Tests already force it on for themselves, so nothing there changed.
- `Taskfile.yml` had a real demo password and signing key typed into it (`api:secrets`, `postman:on`, `postman:off`). Rubric says no secrets in Git, so those tasks now take your own values on the command line (`task api:secrets SIGNING_KEY=... DEMO_PASSWORD=...`). `postman:off` doesn't need a password at all. The old values are still in old commits, so don't reuse them anywhere.
- Root README listed task names that don't exist (`task db:up`, `task api:run`...). They match the Taskfile now.
- `api:secrets` and `postman:on` run silent now, so the password and key I type don't get echoed in the terminal log.
- Four leftover `var`s (`BearerTokenHandler`, both controller deconstructions, `DotEnvLoader`) got real types.

### Added

- `task apirun-auth`: runs the API with login on.

### Docs

- Root README, API README, `run-it-end-to-end.md`, `week6-semester-api-part1.md` and `project4-secure-api.md` say login ships off and how to turn it on. Startup log line on a fresh clone is `Auth: OFF`.

## 2026-11-27 (CI)

### Fixed

- CI was red on every run. The only workflow that ever ran was GitHub's stock ".NET Core Desktop" template (PR #93): it still had the `your-solution-name` placeholders, ran a bare `dotnet test` on a Windows box, then tried to sign and package a WPF app with a certificate we don't have. Nothing in it fit a MAUI app, so it could never pass.

### Added

- `.github/workflows/ci.yml`: runs `GritTrack.Api.Tests` and `GritTrack.App.Tests` on Ubuntu for every pull request and for pushes to `main` and `dev`. It skips the MAUI app build on purpose (needs the MAUI workload), the real SQL Server tests skip themselves without LocalDB, and test results get uploaded as an artifact.
- `docs/testing.md`: a "CI" section that says what runs on GitHub and what doesn't.

## 2026-11-27 (final project)

### Fixed (Final Project, Codex review on PR #101)

- Deleting a course that was made offline and never synced left its assignments on the phone. The next offline course reuses the same negative ID, so it picked them up. `OfflineCourseRepository` now takes an optional `onTemporaryCourseDiscarded` callback and `MauiProgram` hooks it to `LocalAssignmentStore.RemoveCourseAsync`.
- Sync took a change off the waiting list without updating the saved copy of the course list. If the refresh right after couldn't reach the server, an edit could flip back or a deleted course could reappear. Sync now writes each change that went through (or was already gone) into the saved copy first.
- `CourseService` answered 409 "duplicate course code" for ANY database save failure. It now only does that for SQL Server's unique-index errors (2601 and 2627), so other failures come out as a normal server error instead of a fake duplicate message.

### Added

- Three tests in `OfflineCourseRepositoryTests.cs`: deleting an unsynced course clears its temporary ID, and the list still shows a just-synced edit (and doesn't bring back a just-synced delete) when the refresh can't reach the server.

### Fixed (Codacy and Sonar)

- `OfflineCourseRepository.SendAsync`: the `switch` on `change.Kind` had no `default`. Added one that throws `InvalidOperationException`, so a new `PendingChangeKind` that sync doesn't know about fails loudly instead of getting skipped and lost.
- `CourseListPageModel` constructor had 9 parameters (limit is 8). Moved login, sync, photo and reminder services into one new `CourseListPageModelServices` class (`PageModels/CourseListPageModelServices.cs`). The constructor is down to 6 parameters and nothing else in the page model changed. Registered in `MauiProgram.cs`.

## 2026-11-25 (Postman and test fixes)

### Fixed

- Newman / Postman run with the **Auth OFF** environment was 40/41. "Login - correct password" got a 400 instead of a 404 because `demoPassword` ships blank, and the API checks for a password in the body before it says the login route is off. That request now has a pre-request script that fills in a stand-in password, only for itself and only when auth is off and the password is blank. Auth OFF is 41/41 out of the box now, Auth ON is still 42/42 with your real password.

- `GritTrack.App.Tests` was 4 red out of 121. The `BearerTokenHandler` read tests still said reads never get the token, but the handler was changed on 2026-11-15 to send it on every request once you're signed in. Swapped them for tests that match: reads get the token when signed in, and still go out with no header when signed out. 121/121 now.

### Added

- Two tests in `PostmanFilesTests.cs` that lock the stand-in in place and make sure it never gets saved into the environment.

## 2026-11-25 (final project)

### Fixed (Final Project)

- `AndroidManifest.xml` was missing the storage permissions MAUI's MediaPicker docs list for Android 12 and older (`READ_EXTERNAL_STORAGE` and `WRITE_EXTERNAL_STORAGE`, both `maxSdkVersion="32"`) and `READ_MEDIA_IMAGES` for Android 13+. Without them, Take Photo and Pick From Gallery can fail on older phones and emulators.

### Added

- `GritTrack.App.Tests/AndroidManifestTests.cs`: 10 tests that read the real manifest and check every permission the final project features need.

## 2026-11-18

### Fixed

- `JsonCourseRepository.ReadAllAsync` now catches `FileNotFoundException` and `DirectoryNotFoundException` (empty list) and `JsonException` (busted file gets moved to `Data/courses.corrupt.json`, then starts fresh). Before, a corrupt `courses.json` would 500 every request.

### Added

- `docs/singleton-vs-scoped.md`: why the JSON repo is a singleton and the SQL repo is scoped.
- Comment in `Program.cs` spelling out the scoped rationale for `SqlCourseRepository`.

## 2026-11-17 (final project)

### Added (Final Project)

- **Assignment photos.** The course page now lists its assignments. Tap one to take a photo or pick one from the gallery, and it's saved on the phone and shown on the assignment. `Services/Photos/PhotoService.cs`, `PageModels/AssignmentRowItem.cs`.
- **Offline mode + sync.** When the API can't be reached the course list loads from a saved copy and changes go on a waiting list. A card on the course list shows what's waiting, with **Sync Now**. `Services/Offline/`.
- **Due date reminders.** A notification at 9 AM the day before an assignment is due. Android only, through the `Plugin.LocalNotification` package. `Services/Reminders/`, `Platforms/Android/AndroidReminderService.cs`.
- Mark an assignment done from the same card.
- 33 new tests in `GritTrack.App.Tests` (offline rules, sync, reminder timing, GPA math, assignment store).
- `docs/final-project-proposal.md` and `docs/final-project.md`. README: features, Demo Login, AI Use Note.

### Changed

- `ApiResponseReader` now throws `ApiUnreachableException` when the server never answers and `ApiNotFoundException` for a 404. Both are still `ApiRequestException`s with the same messages, so nothing that catches the old one breaks.
- `ICourseRepository` has one new method, `UpdateAssignmentLocalAsync`.
- `AndroidManifest.xml`: camera and notification permissions.
- Dropping a course also clears its reminders and photos.

## 2026-11-15

### Project 4 cleanup

- `.env.example` still had merge conflict lines (`<<<<<<< HEAD` and friends) in it. Cleaned up, and `SQL_PORT` is kept.
- `BearerTokenHandler` now puts the login token on every request once you are signed in, not only on writes. Reads still work signed out. New API test proves a bad token can't lock you out of browsing.
- `GritTrack.Api/README.md` named things that don't exist: the volume is `gritrack-sql-data`, the compose service is `sql`, and the startup lines say `Auth: ON` / `Auth: OFF`.
- `docs/project4-secure-api.md` now uses the real names (`GritTrackDbContext`, `WriteAccess`, `RunWriteAsync`, `Database:*` + `MSSQL_SA_PASSWORD`).
- Root `README.md`: new Quick Start (compose up to running app), and the platform list only shows what the project really targets (Android, plus Windows on a Windows PC).
- Deleted `.fuse_hidden0000001e00000002`, a junk copy of the README that got committed by accident.

### Fixed

- Duplicate course codes could sneak in with extra spaces. `" CS201 "` was trimmed when it got saved but not when `CourseService` checked for a duplicate, so the JSON data source let a second `CS201` through. The check trims now (create and update).

### Added

- `JsonCourseRepositoryTests.cs`: tests for the JSON file repo (missing file, empty file, ids, 20 saves at once, temp file cleaned up).
- An API test for the fix above (same course code with spaces around it gets a 409).
- Endpoint table in the root `README.md`, and a "what a course has to look like" table in `GritTrack.Api/README.md`.
- `docs/week6-semester-api-part1.md`: where each Week 6 requirement lives, plus the video order.

## 2026-11-14

### Fixed

- What-if GPA simulator opened empty after importing assignments from the Mid-State Hub, because the list page never reloaded them. It now re-reads assignments every time it opens.
- Simulator GPA no longer moves before you touch anything: courses with nothing simulated keep their real grade.
- Simulator skips assignments worth 0 points.

### Changed

- Simulator moved into the shared bottom card, with Now / Projected / change, a "Set everything upcoming to" label on the percent buttons, a scenario line, per course letter grades, and an empty state.
- Validation: bad boxes get a pink outline and their own message; errors show in a big banner (`ErrorBanner`) next to the button you tapped. Course Code is now checked on the phone, matching the API. See `docs/validation-ux.md`.

### Added

- `[ProducesResponseType]` on every `CoursesController` action so the OpenAPI document lists 200/201/204/400/401/404/409.
- Postman: a non-numeric id request (404) and a Problem Details check on the duplicate course 409.
- Grades must be real letter grades (A, A-, B+ ... D-, F); `ZZ` now gets a 400. JSON writes ignore request cancellation so a temp file can't be left half written.
- `Controls/ValidatedField`, `Controls/ErrorBanner`, `PageModels/SimulatedCourseResult`, `docs/validation-ux.md`.

## 2026-11-12

### Added

- `docs/run-it-end-to-end.md`: fresh Windows machine to everything running. Podman for SQL Server, the login secrets, the API (Json / SqlServer / auth off), the Windows app, the Android emulator (finding `adb`, installing the API 36 platform, the `-p:` quoting), Postman, tests, and a "when something breaks" table (including the emulator showing an empty list). Linked from `README.md` and `GritTrack.Api/README.md`.

### Fixed

- Page content was dead on Windows: couldn't type in Add Course, the Mid-State Hub "Open" cards did nothing, and "Set starting GPA" wouldn't tap. Cause: `BluOSBottomSheet` is laid over the whole page, and even hidden, that invisible layer was catching the clicks. It now turns `InputTransparent` on while closed and off while the card is open (`Controls/BluOSBottomSheet.xaml.cs`).

## 2026-11-07

### Added

- `GritTrack.App.Tests`: tests for the MAUI app's non-visual code. Sign in and sign out, saving and restoring the token, `RunWriteAsync` (401, login, same save again), `BearerTokenHandler`, `ApiResponseReader`, `ApiCourseRepository`, and `LocalAssignmentStore` (survives a restart, duplicates, a broken file). It compiles the app's real source files into the test project, so there are no copies. Added to `GritTrack.slnx`.
- `GritTrack.Api.Tests/Sql`: tests for the SQL Server side. Connection string, the `.env` loader, startup migration retries, the `InitialCreate` migration and a "forgot to add a migration" check, and `SqlCourseRepository` plus the migrations against a real SQL Server (LocalDB, skipped on machines without it).
- `GritTrack.Api.Tests/Postman`: checks that the Postman collection and both environments are valid and consistent (no undefined variables, names match the status the script checks, no secrets), and that the four `.github/instructions` files agree with themselves.
- `GritTrack.Api/Data/DatabaseMigrationRunner.cs`: the startup migration retry loop, moved out of `Program.cs` so it can be tested. Same behavior: 6 tries, 5 seconds apart, warning logs only the exception type.
- `docs/testing.md`: what each test project covers and how to run it.

### Fixed

- Student Life card (Mid-State Engage) in `MidStateHubPageModel.cs` was pointing at `https://engage.midstate.edu`, which was a guess. It now opens the real Engage portal: `https://mstc.campuslabs.com/engage/`.
- MyMSTC Student Center card (Portals & Admin: registration, transcripts, financial aid, billing) was pointing at `https://mymstc.mstc.edu`, another guess. It now opens `https://myportal.mywilm.com/psc/MSTC/EMPLOYEE/EMPL/c/NUI_FRAMEWORK.PT_LANDINGPAGE.GBL`.

## 2026-10-27

### Added

- Mid-State Hub tab (`Pages/MidStateHubPage.xaml`, `MidStateHubPageModel.cs`): quick-launch cards for Blackboard, Teams, Jira, Engage, MyApps and MyMSTC, plus a syllabus importer: Parse shows a preview of the assignments, then Import puts them on the course you pick. Import stays locked until a course is picked and something is parsed.
- The course picker for the importer uses the shared `BluOSBottomSheet`, same as the grade picker on `AddCoursePage`.
- `AppShell.xaml` now has a bottom `TabBar` with Courses and Mid-State Hub, styled with the dynamic `AccentColor`.
- `MauiProgram.cs` registers `MidStateHubPageModel` and `MidStateHubPage`.
- `ICourseRepository.SaveAssignmentsLocalAsync` and `GetAssignmentsLocalAsync`, implemented in `ApiCourseRepository` and `InMemoryCourseRepository`.
- Duplicate check on import (`AssignmentDuplicateRule`, `AssignmentImportResult` in `Services/AssignmentImportResult.cs`): same title (trimmed, no case) + same due day is skipped, including repeats inside one paste. `SaveAssignmentsLocalAsync` now returns added / skipped counts and the hub status shows them.
- `Services/LocalAssignmentStore.cs`, registered in `MauiProgram.cs`, saving assignments to `local-assignments.json` in the app data folder.
- `docs/mid-state-hub.md`.

### Heads up

- The API only stores name, code, instructor, credits and grade. Imported assignments are saved to `local-assignments.json` by `LocalAssignmentStore` (through `ICourseRepository.SaveAssignmentsLocalAsync`) and put back on each course by `ApiCourseRepository`, so they survive restarts. Swap to the real endpoint at the TODO in `ApiCourseRepository` once it exists.
- Import now checks sign-in itself (`IsSignedIn` / `RequestLoginAsync`), since a local save never gives `RunWriteAsync` a 401 to react to.
- `SaveCourseAsync` no longer handles assignments.

## 2026-10-26

### Changed

- `Colors.xaml` now holds the BluOS palette (scratch blacks, text tones, 6 pastel stops, shared gradient brushes). Default MAUI `Primary`, `Secondary` and friends are remapped so no template purple shows up. `AccentColor` fallback is mint, `ThemeService` still overwrites it at runtime.
- Pages can keep their own gradient brush copies or switch to the shared ones, nothing breaks either way.

### Added

- Course search bar on the course list (name, course code, instructor).
- What-if GPA simulator with sliders and 100/90/80/70% presets, projected GPA, and change from current GPA.
- `SimulatedAssignmentItem` in its own file.
- `docs/course-search-and-gpa-simulator.md`.

### Fixed

- `CourseDetailPage`: course name label is now a Level1 heading and the Try Again button is 44 tall, clearing the a11y-heading and touch target warnings.
- `CourseListPage` and `AddCoursePage` a11y warnings: Try Again, Save Starting GPA, simulator and preset buttons are 44 tall, the simulator sliders have a 44 minimum height, GPA numbers are Level2 headings, the small course code label is 12, and the Credits entry has a semantic label.
- Compiled binding warnings: `CourseListPage`, `CourseDetailPage` and `AddCoursePage` now set `x:DataType`, and the swipe-delete, tap and grade-pill bindings point at the page model type directly.
- Deleting a course from the detail page popped two levels (`Routes.BackTwice`), now pops one (`Routes.Back`) back to the list.
- Projected GPA delta no longer shows mojibake for the plus-minus sign, uses `±`.
- `CourseListPageModel.cs` had a second pasted copy of the file inside it, which caused the CS1529, CS0101, and CS0111 build errors. The duplicate was removed and the navigation-service version was kept.
