# Stargate

The Astronaut Career Tracking System (ACTS), a technical interview exercise: a .NET 10 Web API
and an Angular 22 UI. The requirements are in `exercise1/README.md`. Everything lives in
`exercise1/`:

- `api/`: ASP.NET Core API (`StargateAPI`) with EF Core 10, SQLite, MediatR 12, Dapper and Serilog
- `StargateAPI.Specs/`: xUnit tests for the API
- `ui/`: the Angular app. `ui/CLAUDE.md` holds the Angular and TypeScript guidance.

## Working with the user

- Work in small steps. Explain each one and stop for review. The user reviews every commit on GitHub.
- Commit and push only when asked, one step per commit. When a change has several parts, ask
  whether to commit them separately.
- This repo is the user's own (`GoDasher/stargate`). Never interact with the original exercise
  repository.
- Ask before decisions that are the user's to make: scope, behavior changes, API contracts.

## Commands

API (run from `exercise1/`):

```
dotnet run --project api --launch-profile http   # http://localhost:5204, Swagger at /swagger
dotnet test StargateAPI.Specs
cd api && dotnet ef migrations add <Name> -o Business/Migrations
cd api && dotnet ef database update              # the user applies migrations to starbase.db themselves
```

A running API locks `api/bin`, which makes builds fail. It's fine to stop the user's API to
build. Stop anything you start yourself, and check by process name that it's gone.

UI (run from `exercise1/ui/`; it needs Node 26, pinned in `.node-version` and managed by fnm):

```
npm start                     # ng serve on :4200; proxies /api/* to http://localhost:5204
npx ng test --watch=false     # Vitest
npx ng build
npx prettier --write <files>  # format new or changed files only, never the whole tree
```

From the agent's shell, run Node tools as `fnm exec --using=26 npx.cmd ...`.

## API architecture

- Controllers only build a MediatR request and return `this.GetResponse(result)`. They have no try/catch.
- Validation lives in `IRequestPreProcessor<T>` classes. MediatR 12 does **not** discover these,
  so each one must be registered in `Program.cs` with `cfg.AddRequestPreProcessor<T>()`.
  Pre-processors always run before any pipeline behavior.
- To reject a request, throw `BadHttpRequestException(message, statusCode)`: 400 by default,
  404 for an unknown person. Messages are shown to users, so say what went wrong, e.g.
  "A person named X already exists". `GlobalExceptionHandler` turns every exception into a JSON
  `BaseResponse`. Unexpected exceptions become a 500 with a generic message.
- Handlers mix EF Core and Dapper. All raw SQL must be parameterized (`@Name`), even for values
  that came from the database.
- Every API response carries `success`, `message` and `responseCode` (`BaseResponse`).

## Database

- SQLite file `api/starbase.db`, which is gitignored. Schema changes go through EF migrations.
- **Never put seed data in a migration.** Migrations reach production. Sample data comes from
  `StargateSeeder` through `UseSeeding`/`UseAsyncSeeding`, in Development only. `dotnet ef` runs
  as Development by default, so `database update` also seeds.
- EF 10 refuses to migrate when the model has changed without a migration
  (`PendingModelChangesWarning`). Add the migration.

## Logging

- Serilog: the console sink and levels come from `appsettings.json`. The `ProcessLogSink`
  database sink is added in `Program.cs`. It writes batches to the `ProcessLog` table and skips
  EF Core's own events, which would otherwise feed back into it. `preserveStaticLogger: true`
  keeps each host's logger separate.
- `GlobalExceptionHandler` logs rejections as Warning and unexpected exceptions as Error.
  `RequestLoggingBehavior` logs each successful MediatR request with its contents.
- Logging code gets no tests, by the user's decision.

## Code style

- C#: match the existing code, not a style guide. That means block-scoped namespaces, `_camelCase`
  fields, `var`, `z => ...` lambdas in queries, and braces on new lines. `.editorconfig` holds the formatting.
- Spec files use their own established style: file-scoped namespaces, `sealed` classes, explicit
  types, and test names that read as sentences (`Rejects_a_duplicate_name_as_a_bad_request`).
- Angular: see `ui/CLAUDE.md`. In short: standalone components, signals, `inject()`,
  `@Service()`, Signal Forms and native control flow. Feature folders are `people/`,
  `astronaut-duties/`, `shared/` and `theme/`.

## Testing

- New behavior and bug fixes are test-first: show the test failing for the right reason, then
  make it pass. Logging and pure styling are the exceptions.
- API specs:
  - `TestDatabase` provides an in-memory SQLite database with the real migrations, for handler
    and pre-processor specs.
  - `StargateApiFactory` runs the whole API against a named shared-cache in-memory database. Each
    context opens its own connection, because the log sink writes on a background thread.
- UI specs use `provideHttpClientTesting()` and `HttpTestingController`. While a resource request
  is open, `fixture.whenStable()` never resolves, so use `TestBed.tick()` to send the request,
  flush it, then await `whenStable()`.

## Accessibility and theming (UI)

- WCAG AA is required. Use real labels, `scope="col"` table headers, `role="status"` or
  `role="alert"` for loading and error messages, visible `:focus-visible` rings, and keyboard
  access for anything clickable.
- Colors are tokens in `ui/src/styles.scss` using `light-dark()`. Check the contrast of any new
  color pairing in both modes. `ThemePreference` switches modes by setting `color-scheme` on `<html>`.
- Decorative icons go in CSS `content: '…' / ''`, so they stay out of accessible names and
  test-visible text.
- Toggle buttons keep a fixed label and report their state with `aria-pressed`.
