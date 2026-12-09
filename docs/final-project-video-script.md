# Final Project Video Script

Read-along script for the 5 to 8 minute walkthrough. Each clip says what to have open, what to do, and what to say.
Lines in **[brackets]** are notes for me, not things to read out loud.

It's around 1,000 spoken words, so about 7 and a half minutes at a normal pace with the clicking in between.

## Before you hit record

- [ ] SQL Server container up: `task dbup` (or `docker compose up -d`), then `docker compose ps` says **healthy**
- [ ] Login secrets already set once (`task api:secrets SIGNING_KEY=... DEMO_PASSWORD=...`)
- [ ] API running with SQL Server **and** login on, in its own terminal (PowerShell):

```powershell
$env:DataSource = "SqlServer"; $env:Auth__Enabled = "true"; dotnet run --project GritTrack.Api
```

- [ ] Emulator `emulator-5554` running with the app installed:

```powershell
dotnet build GritTrack/GritTrack.csproj -t:Run -f net10.0-android -p:AdbTarget="-s emulator-5554"
```

- [ ] Signed **out** in the app so clip 1 starts clean
- [ ] One course with a few assignments on it (Mid-State Hub, **Parse Assignments**), and one assignment due in 2 or 3 days for the reminder
- [ ] A photo already in the emulator's gallery (take one with the emulator camera app once)
- [ ] VS Code (or Visual Studio) open on the repo with these tabs ready:
  `MauiProgram.cs`, `Services/Offline/OfflineCourseRepository.cs`, `Services/Offline/PendingChangeRules.cs`, `Services/Photos/PhotoService.cs`, `PageModels/CourseDetailPageModel.cs`
- [ ] A third terminal sitting in the repo folder for the tests
- [ ] Something to look at the database with (VS Code SQL Server extension, Azure Data Studio, or `sqlcmd` in the container)

---

## Clip 1: Intro (about 30 seconds)

**On screen:** the app on the emulator, course list, signed out.

**Say:**

> Hey, I'm Blu, and this is GritTrack, my course and GPA tracker. For the final I picked Option 1, extend my existing app. GritTrack already had a .NET MAUI app, an ASP.NET Core API with login, and SQL Server in a Docker container from Project 4. For the final I added three things on top: assignment photos with the camera and the gallery, offline mode with sync, and due date reminders. I'll show the app, the API and database running, walk through the code, run the tests, and then talk about how I used AI to build it.

---

## Clip 2: The API, the database and login (about 1 minute)

**On screen:** the API terminal, scrolled up to the first log lines. Then the app.

**Do:** point at the startup lines. Then in the app, while signed out, fill in a new course and hit Save. The login page pops up. Sign in as `demo` and the save finishes.

**Say:**

> Here's the API running. These first lines say Data source SqlServer and Auth ON, so it's saving to SQL Server in the container and every write needs a token.
>
> Over in the app I'm signed out. I can still browse my courses, but my GPA and grades are hidden, because if you're not signed in you're not a student here. I'll fill in a new course and hit Save, and since saving is a write, the app sends me to the login page first. I'll sign in as the demo user. The password isn't in the repo, I set it myself with User Secrets.
>
> And the save finishes on its own after I log in. That went to the API with my token on it, and now my GPA card shows up too. So login from Project 4 still works, and I didn't break it adding the new stuff.

---

## Clip 3: Assignment photos (about 1 minute)

**On screen:** the app.

**Do:** open the course with assignments, tap an assignment, **Take Photo**, snap one with the emulator camera. Then on another assignment, **Pick From Gallery**. Then close the app all the way (swipe it off recents) and open it again, go back to the course.

**Say:**

> This is the hardware feature. I open a course, and it lists its assignments. I tap one, and this card comes up. I'll hit Take Photo, and that opens the camera. Snap, and now the photo is on the card and there's a little preview in the list.
>
> On this other one I'll use Pick From Gallery instead, same deal.
>
> Now I'm going to close the app all the way and open it back up. Go back to the course, and the photos are still there. That's because the app doesn't keep the picker's file, that one is temporary. It copies the photo into its own folder in app data, and only saves the file name on the assignment.
>
> And it handles the stuff that can go wrong. If the phone has no camera, it tells you to use the gallery. If you say no to the camera permission, it tells you how to turn it back on, and the gallery still works. If you just back out of the camera, nothing happens, because backing out isn't an error.

**[Optional, if you have time: deny the camera permission once in emulator settings and show the message.]**

---

## Clip 4: Offline mode and sync (about 1 minute 15 seconds)

**On screen:** the API terminal and the app side by side if you can. Then the database.

**Do:** stop the API (Ctrl+C). In the app, pull to refresh, then add or edit a course. Show the sync card and the **Waiting to sync** tag. Start the API again (same command, up arrow). Tap **Sync Now**. Then show the row in the database:

```sql
SELECT Id, CourseCode, Name, CurrentGrade FROM GritTrack.dbo.Courses;
```

**Say:**

> This is the feature that was new to me, offline mode. I'm going to kill the API, so the server is just gone.
>
> The app doesn't crash or show a blank screen. It loads the course list from the copy it saved on the phone, and this card says I'm offline. I'll add a course anyway. It shows up with Waiting to sync, and the card says one change is waiting.
>
> Now I'll start the API back up and hit Sync Now. The card goes away, the course gets its real ID from the server, and if I look in SQL Server, there's the row.
>
> A few rules make this work. The app keeps one waiting change per course, so if I add something and then edit it before syncing, it just sends the final version. If I add something and delete it before syncing, it never bothers the server at all. Sync sends things oldest first and saves the list after every single one, so if it dies halfway it never sends the same thing twice. If the server says no to one, like a course code that's already taken, that one stays on the list with the reason and the rest still go through.

---

## Clip 5: Reminders (about 30 seconds)

**On screen:** the app, then pull down the notification shade if one fired.

**Do:** open the assignment that's due in a couple of days, turn on the reminder, read the message.

**Say:**

> Last feature, reminders. I turn on a reminder for this assignment, and it says reminder set for 9 AM the day before it's due. If that time already passed it does 9 AM the day of, and if it's already due, it tells me there's nothing left to remind about. Marking it done or dropping the course cancels the reminder. If notifications are off for the app, it says how to turn them on.

---

## Clip 6: Code walkthrough (about 1 minute 15 seconds)

**On screen:** the editor tabs, in this order.

**Do and say, one tab at a time:**

**`MauiProgram.cs`**, scroll to where the services get registered.

> Everything is MVVM with dependency injection. Pages only bind, page models own the commands, and anything that touches the phone, the camera, notifications, files, the network, is a service handed in right here. The rest of the app still asks for an ICourseRepository. I just hand it the offline version, so none of my page models had to learn about offline mode.

**`OfflineCourseRepository.cs`**, show `GetCoursesAsync`, then `SyncAsync`.

> This is the part I'm proudest of. It wraps the API repository. When the API can't be reached, it catches ApiUnreachableException and falls back to the phone. This is SyncAsync. It walks the waiting list oldest first, and each answer from the server has its own path: OK comes off the list, can't reach the server stops everything, not found means it's already gone, a no stays on the list with the reason, and a 401 sends you to log in.

**`PendingChangeRules.cs`**

> The waiting list rules live in their own class with no files and no network, which is why I can unit test all of them.

**`PhotoService.cs`**, show `TakePhotoAsync` and `KeepCopyAsync`.

> Here's the camera. It checks if capture is supported, asks for the permission, and every way it can fail comes back as a result with a message instead of a crash. KeepCopyAsync copies the photo into app data under a new name, with the streams in await using so they get closed.

**`CourseDetailPageModel.cs`**, show `AttachPhotoAsync`.

> And the page model just calls the service, saves the file name on the assignment, deletes the old photo, and the finally block always turns the busy spinner back off, even if something throws.

---

## Clip 7: Tests (about 1 minute)

**On screen:** the test terminal.

**Do:** run both, one after the other.

```bash
dotnet test GritTrack.App.Tests/GritTrack.App.Tests.csproj
```

```bash
dotnet test GritTrack.Api.Tests/GritTrack.Api.Tests.csproj
```

**[Before recording, run them once and swap the real numbers into the line below.]**

**Say:**

> My testing framework is xUnit, and there are two test projects. The app tests cover the offline rules, sync against a fake server with real files, the reminder timing, the GPA math, and the Android manifest, so if someone deletes the camera permission the tests go red. The API tests spin up the real API in memory and hit the endpoints, login and validation.
>
> **[App tests: ___ passed. API tests: ___ passed.]** All green. The tests can't open a real camera or show a real notification, so those I checked by hand on the emulator, which is what you just saw.

---

## Clip 8: How I used AI (about 1 minute)

**On screen:** the GitHub repo, the pull requests list (closed). Then `docs/code-layout.md`, then the README's AI Use Note.

**Say:**

> Last thing, how I used AI. The assignment says that's fine as long as I can explain the code, and I just walked you through it.
>
> I used Claude as my main coding partner, and I ran it like a crew instead of one big chat. The final project got its own branch, and every fix after that came in as its own small pull request, like the Android permissions, the Codacy fixes and the review fixes, so I could read them one at a time. I picked the option and the features, and my proposal spells out every failure case I wanted handled.
>
> I didn't trust one AI to check its own work. On the big PR I had Codex do a separate review, and it caught three real bugs: assignments left behind when you delete an offline course, a stale cache after sync, and the API calling every database error a duplicate. Codacy and Sonar caught a missing default case and a constructor with too many parameters. Every one of those got fixed with a test, and it's all written up in my changelog.
>
> I wrote the rules it follows down in this code layout doc: the real build and test commands, how the repo is laid out, and my house rules, like no var and update the docs with the code. On top of that, nothing merges without me reading the PR, and the tests have to pass. All of that is in the AI Use Note in my README.
>
> That's GritTrack. Thanks for watching.

**[Adjust any line in this clip that doesn't match how you actually worked. It's your story.]**

---

## Timing cheat sheet

| Clip | What | About |
| --- | --- | --- |
| 1 | Intro | 0:30 |
| 2 | API, database, login | 1:00 |
| 3 | Photos | 1:00 |
| 4 | Offline + sync | 1:15 |
| 5 | Reminders | 0:30 |
| 6 | Code walkthrough | 1:15 |
| 7 | Tests | 1:00 |
| 8 | How I used AI | 1:00 |
| | **Total** | **about 7:30** |

Running long? Drop the optional permission bit in clip 3, and say only the `MauiProgram` and `OfflineCourseRepository` parts of clip 6. That saves about a minute. Running short? Do the optional permission bit.
