# RazorX

A hypermedia-driven ASP.NET Core app: **Blazor components rendered on the server** (static SSR) made interactive with **htmx**, styled with **Tailwind CSS v4 + daisyUI v5**, persisted with **EF Core**, organised as **clean / onion architecture**.

There is no client-side framework, no SignalR circuit and no WebAssembly. The server returns HTML, both full pages and small fragments, and htmx swaps it into the page.

> **New to the stack?** [DOCUMENTATION.md](DOCUMENTATION.md) explains every technology, the architecture, how a request flows through the system (with diagrams), the benefits and trade-offs, and where to learn more.

## Prerequisites

| Tool | Why |
|------|-----|
| [.NET 10 SDK](https://dotnet.microsoft.com/download) | Build and run |
| [Node.js 18+](https://nodejs.org) | Tailwind CSS / daisyUI build and htmx copy (runs automatically during `dotnet build`) |

## Getting started

```bash
dotnet tool restore          # installs dotnet-ef (local tool)
dotnet run --project src/RazorX.Web
```

The first build runs `npm install` and compiles `Styles/app.css` → `wwwroot/css/app.css`. In Development the database is migrated and seeded with sample contacts on startup (see `appsettings.Development.json`).

While editing markup, run Tailwind in watch mode alongside `dotnet watch`:

```bash
cd src/RazorX.Web
npm run watch                # terminal 1
dotnet watch                 # terminal 2
```

Run the tests:

```bash
dotnet test
```

## Solution layout

```
src/
  RazorX.Domain/          Entities and business rules. No dependencies.
  RazorX.Application/     Use cases (services), DTOs, validation, ports (IContactRepository, IUnitOfWork).
  RazorX.Infrastructure/  EF Core: DbContext, entity configurations, repositories, migrations, seeding.
  RazorX.Web/             Composition root + presentation: Blazor components, htmx endpoints, Tailwind.
tests/
  RazorX.Domain.Tests/        Entity invariants.
  RazorX.Application.Tests/   Services against an in-memory fake repository.
  RazorX.Web.Tests/           Full HTTP pipeline (WebApplicationFactory + in-memory SQLite).
```

Dependencies point inward: `Web → Infrastructure → Application → Domain`. Web references Infrastructure only to wire up DI in `Program.cs`. Components and endpoints talk to Application services.

### Inside the Web project

```
Components/
  App.razor               <html> shell: htmx config, hx-boost, antiforgery header
  Layout/                 MainLayout (navbar, shared modal, toast stack), NavBar, ThemeToggle
  Pages/                  Home, NotFound, Error
  Shared/                 Reusable components: TextField, FieldFeedback, Icon
Features/
  FeatureEndpoints.cs     Maps every feature's htmx endpoints under /hx (with antiforgery filter)
  Contacts/
    Pages/                Full pages (@page routes)
    Components/           Fragments (rows, forms, cards, buttons)
    ContactEndpoints.cs   Minimal API endpoints that return fragments
    ContactRoutes.cs      Every URL the feature uses
    ContactEvents.cs      Client events raised via HX-Trigger
Htmx/                     Reusable htmx plumbing: request/response header helpers, Fragment.Render<T>, filters
Shared/                   App conventions: toasts, closeModal
Styles/app.css            Tailwind entry point (compiled to wwwroot/css/app.css)
wwwroot/js/site.js        Theme toggle, modal, toasts, error feedback (about 100 lines)
```

## How the hypermedia approach works here

1. **Pages** are normal Blazor components with `@page`, rendered on the server. `<body hx-boost="true">` turns links into AJAX navigations that swap the body.
2. **Fragments** are Blazor components too. Endpoints under `/hx/...` return them with `Fragment.Render<TComponent>(new { Param = value })`, which renders the component without a layout.
3. **Interactivity** comes from `hx-get`, `hx-post`, `hx-put`, `hx-patch` and `hx-delete` attributes, plus `hx-target` / `hx-swap`.
4. **Server → client signals** use response headers, through `HttpContext.Response.Htmx()`:
   - `.Trigger("contactsChanged")`: components listening with `hx-trigger="contactsChanged from:body"` refresh themselves.
   - `.Toast("Saved", ToastLevel.Success)` and `.CloseModal()`: app conventions handled by `site.js`.
   - `.Location(url)`, `.ReplaceUrl(url)`, `.Retarget(...)`, `.Reswap(...)`, `.Refresh()`.
5. **Validation**: failed validation returns **422** with the re-rendered form. htmx is configured in `App.razor` to swap 422 responses. Other 4xx/5xx responses become error toasts.
6. **Security**: the antiforgery token is sent as a header on every htmx request (`hx-headers` on `<body>`). `AntiforgeryValidationFilter` rejects unsafe requests without it.

## Adding a feature (checklist)

1. **Domain**: add the entity in `RazorX.Domain/<Feature>/`. Change state only through methods.
2. **Application**: add the DTO, the input model, a validator, `I<Feature>Repository`, `I<Feature>Service` and the service, then register it in `DependencyInjection.cs`.
3. **Infrastructure**: add a `DbSet` to `AppDbContext`, an `IEntityTypeConfiguration<T>` in `Configurations/`, and a repository, then register it in `DependencyInjection.cs`.
4. **Migration**:
   ```bash
   dotnet ef migrations add Add<Feature> --project src/RazorX.Infrastructure --startup-project src/RazorX.Web
   ```
5. **Web**: create `Features/<Feature>/` with pages, fragment components, `<Feature>Routes`, `<Feature>Endpoints`, then add `hx.Map<Feature>Endpoints()` in `FeatureEndpoints.cs` and a link in `NavBar.razor`.
6. **Tests**: add tests at each layer, following the contacts examples.

## Removing the demo

Delete `Features/Contacts`, the contact files in Application/Domain/Infrastructure, `Seeding/SampleContacts.cs`, and the Contacts tests. Remove the `Contacts` references from `FeatureEndpoints.cs`, `NavBar.razor`, `_Imports.razor`, `AppDbContext.cs`, `DatabaseInitializer.cs` and both `DependencyInjection.cs` files. Then delete `Persistence/Migrations` and add a fresh `InitialCreate`.

## Configuration

| Setting | Default | Meaning |
|---------|---------|---------|
| `ConnectionStrings:DefaultConnection` | `Data Source=app.db` | Database connection |
| `Database:Initialization` | `None` (Development: `Migrate`) | `None`, `Migrate` or `EnsureCreated` at startup |
| `Database:SeedSampleData` | `false` (Development: `true`) | Seed demo contacts when empty |
| MSBuild `SkipFrontendBuild` | `false` | `dotnet build -p:SkipFrontendBuild=true` skips npm/Tailwind |
