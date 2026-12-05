# AGENTS.md

How AI coding tools should work in this repo. Short on purpose.

## What this is

GritTrack: a MAUI app on `net10.0` (Android emulator is the main target) plus an ASP.NET Core API with JWT login. Courses save to a JSON file or SQL Server in Docker. Assignments, photos and the offline waiting list live on the phone.

## Layout

- `GritTrack/` the MAUI app. MVVM: `Pages/` only bind, `PageModels/` own the commands, `Services/` do the work and come in through dependency injection in `MauiProgram.cs`.
- `GritTrack.Api/` the API. Postman collection and environments are in `GritTrack.Api/postman/` (the only copy).
- `GritTrack.App.Tests/` app tests. They compile the app's real source files with `<Compile Include>` links, so no emulator needed.
- `GritTrack.Api.Tests/` API tests. SQL Server ones skip themselves without LocalDB.
- `docs/` dev notes. `docs/CHANGELOG.md` gets an entry for every change. `docs/code-layout.md` is the map of what lives where.

## Commands

```bash
dotnet test GritTrack.App.Tests/GritTrack.App.Tests.csproj
dotnet test GritTrack.Api.Tests/GritTrack.Api.Tests.csproj
dotnet run --project GritTrack.Api
```

Run the app on the emulator (needs the MAUI Android workload, so Windows or Visual Studio):

```powershell
dotnet build GritTrack/GritTrack.csproj -t:Run -f net10.0-android -p:AdbTarget="-s emulator-5554"
```

## Rules

- Never `var`. Write the real type. Full word names, no single letters. `.editorconfig` flags `var` in the editor.
- Every class and public member gets a `/// <summary>`. Long files get `// /* ---------- section ---------- */` headers. Comments say why, in plain words.
- Logic that isn't about the screen (math, rules, storage) goes in a service in `Services/` so the tests can reach it. Page models just call it.
- Anything that touches the phone (camera, files, notifications, network) is a service behind an interface, never called from a page.
- New app source a test needs goes in the `<Compile Include>` list in `GritTrack.App.Tests.csproj`.
- No secrets in git. SQL password lives in `.env`, signing key and demo password in User Secrets.
- Tests green before a PR. Update `README.md`, `docs/` and `docs/CHANGELOG.md` with the code.
- One change per branch (`mavscript/<name>`), one pull request, I review and merge.
- Plain words in docs and PRs. No long dashes.
