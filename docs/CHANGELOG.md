# Changelog

## 2026-11-27

### Fixed (Final Project, Codex review on PR #101)

- Deleting a course that was made offline and never synced left its assignments on the phone. The next offline course reuses the same negative ID, so it picked them up. `OfflineCourseRepository` now takes an optional `onTemporaryCourseDiscarded` callback and `MauiProgram` hooks it to `LocalAssignmentStore.RemoveCourseAsync`.
- Sync took a change off the waiting list without updating the saved copy of the course list. If the refresh right after couldn't reach the server, an edit could flip back or a deleted course could reappear. Sync now writes each change that went through (or was already gone) into the saved copy first.
- `CourseService` answered 409 "duplicate course code" for ANY database save failure. It now only does that for SQL Server's unique-index errors (2601 and 2627), so other failures come out as a normal server error instead of a fake duplicate message.

### Added

- Three tests in `OfflineCourseRepositoryTests.cs`: deleting an unsynced course clears its temporary ID, and the list still shows a just-synced edit (and doesn't bring back a just-synced delete) when the refresh can't reach the server.

### Fixed (Codacy)

- `OfflineCourseRepository.SendAsync`: the `switch` on `change.Kind` had no `default`. Added one that throws `InvalidOperationException`, so a new `PendingChangeKind` that sync doesn't know about fails loudly instead of getting skipped and lost.
- `CourseListPageModel` constructor had 9 parameters (limit is 8). Moved login, sync, photo and reminder services into one new `CourseListPageModelServices` class (`PageModels/CourseListPageModelServices.cs`). The constructor is down to 6 parameters and nothing else in the page model changed. Registered in `MauiProgram.cs`.

### Fixed (Final Project)

- `OfflineCourseRepository.SendAsync` now has a `default` case on its `switch (change.Kind)` that throws an `InvalidOperationException`. Sonar flagged it. Before, a new `PendingChangeKind` with no matching case would just get skipped and the queued change would quietly disappear on sync. Now it fails loud.

## 2026-11-25


### Fixed (Final Project)

- `AndroidManifest.xml` was missing the storage permissions MAUI's MediaPicker docs list for Android 12 and older (`READ_EXTERNAL_STORAGE` and `WRITE_EXTERNAL_STORAGE`, both `maxSdkVersion="32"`) and `READ_MEDIA_IMAGES` for Android 13+. Without them, Take Photo and Pick From Gallery can fail on older phones and emulators.

### Added

- `GritTrack.App.Tests/AndroidManifestTests.cs`: 10 tests that read the real manifest and check every permission the final project features need.

## 2026-11-17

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
