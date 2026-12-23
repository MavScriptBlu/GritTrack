# GritTrack: rules for Claude

## This project
- What it is: a phone app for students to track courses, assignments and grades, plus the API it talks to
- Stack: C# on `net10.0`, a Maui phone app, a web API with controllers, Entity Framework Core, SQL Server
- Run it: `task apirun` for the API, `task app:run-android` or `task app:run-windows` for the app (`task` lists them all)
- Test it: `task test`

## Know before you touch it
- The house rules and the full folder map are in `docs/code-layout.md`. Read it first and follow it.
- Pages show things, page models decide things, services do the work. No logic in code behind.
- The JSON field names in `GritTrack.Api/DTOs/` have to match the app and Postman. Don't rename them on one side only.
- Don't hand edit `Migrations/`.
- If a test needs a new app file, add it to `GritTrack.App.Tests.csproj`.

## How to talk to me
- Casual and short. Plain words, no jargon unless I use it first.
- If I'm wrong, say so straight.
- Give me full files, ready to paste. If a file is huge, tell me and we'll split it up.

## Code
- Never use `var`. Write the real type (`string`, `int`, `bool`, `List<Course>`).
- Full words in every name: `item`, `response`, `index`, `connection`. No single-letter lambdas unless there's no other way.
- Logic that can be reused gets its own file (a controller, service, component or modal). Call it, don't copy-paste it.
- Database access goes through a repository behind an interface, so we're never stuck with one SQL flavor.

## Comments
- Section headers look like CSS blocks: a divider line and a label.
- Inline comments say why it's there and what it does, in my voice.
- 1-2 lines each, 3 at the very most.

## Look and feel
- BluOS look. The colors and styles are already in `GritTrack/Resources/`, so use those.

## Docs
- After each chunk of work, update `README.md`, `docs/CHANGELOG.md`, and any other doc it touches.
- No long dashes in docs, comments or PRs.

## Git
- Stage changes only. Don't commit, branch, or push unless I ask.
- After each chunk, give me a commit message I can paste, written like I wrote it. When a ticket is done, give me a PR summary too.
- When I do ask for a branch, name it `mavscript/rest-of-name`.
- Commits, PRs, and comments are in my name and voice. No co-author lines, no Claude credit, no session links.

## Secrets
- Never read, print, or commit `.env` files or keys. If you need a new variable, add its name with a fake value to `.env.example`.
