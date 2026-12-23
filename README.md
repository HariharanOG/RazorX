# RazorX template

Source for the `razorx` **dotnet new** template: a hypermedia web app built from Blazor SSR components and htmx, with Tailwind CSS v4 + daisyUI v5, EF Core and clean/onion architecture. The template ships with a contacts demo and tests.

This repository is itself a working solution. Open `RazorX.slnx`, press F5, and you are running exactly what the template generates. The generated project gets its own README (from `README.template.md`) and a copy of [DOCUMENTATION.md](DOCUMENTATION.md), the in-depth technical guide (technologies, architecture, request flows with diagrams, benefits, learning resources).

## Install the template

From this folder:

```bash
dotnet new install .
```

Or pack it into a NuGet package you can keep or share:

```bash
dotnet pack template-pack/RazorX.Templates.csproj -o artifacts
dotnet new install artifacts/RazorX.Templates.1.0.0.nupkg
```

Uninstall:

```bash
dotnet new uninstall .                    # if installed from the folder
dotnet new uninstall RazorX.Templates     # if installed from the .nupkg
```

## Create a project

```bash
dotnet new razorx -n Acme.Crm                 # SQLite (default)
dotnet new razorx -n Acme.Crm -db sqlserver   # SQL Server (LocalDB connection string)
dotnet new razorx -n Acme.Crm -db postgres    # PostgreSQL (Npgsql)
cd Acme.Crm
dotnet tool restore
dotnet run --project src/Acme.Crm.Web
```

| Option | Values | Default |
|--------|--------|---------|
| `-n, --name` | Solution and namespace root (replaces `RazorX` everywhere) | folder name |
| `-db, --database` | `sqlite`, `sqlserver`, `postgres` | `sqlite` |
| `--no-restore` | Skip `dotnet restore` after creation | `false` |

Each generated project gets random dev ports. Only the migrations for the chosen provider are included.

## Maintaining the template

- **Edit it like a normal app.** Run it and test it here, then reinstall (`dotnet new install . --force`) to pick up changes.
- **Provider-specific code** uses template conditionals that compile normally in the source: `#if (UseSqlServer)` in C# and `<!--#if (UsePostgres) -->` in MSBuild. The source always builds the SQLite path.
- **Migrations** exist once per provider in `src/RazorX.Infrastructure/Persistence/Migrations/{Sqlite,SqlServer,Postgres}`. The source build compiles only `Sqlite`; `template.json` keeps only the chosen folder. If you change the demo model, regenerate all three:
  ```bash
  # SQLite, in this repo:
  dotnet ef migrations add InitialCreate -p src/RazorX.Infrastructure -s src/RazorX.Web -o Persistence/Migrations/Sqlite
  # SQL Server / PostgreSQL: generate a project with the same name, add the migration there, then copy the folder back:
  dotnet new razorx -n RazorX -o ../razorx-sqlserver -db sqlserver
  ```
- **Template-engine gotchas** (the engine processes every shipped file, comments included):
  - Every `RazorX` is renamed, and so is lowercase `razorx`. Never put it inside an identifier (e.g. a class called `RazorXWebFactory` becomes the invalid `Acme.CrmWebFactory`), and don't write `dotnet new razorx` in shipped comments.
  - Don't write the `#if` keyword in ordinary comments in C# files; the engine treats it as a real conditional.
  - After any change, verify by generating a project with a dotted name for each provider and building it (`dotnet new razorx -n Acme.Crm -o ../check -db postgres`, then `dotnet test`).
- **Package versions** live in `Directory.Packages.props` (NuGet) and `src/RazorX.Web/package.json` (npm).
- **Excluded from generated output**: `.template.config/`, `template-pack/`, this README, build output, `node_modules`, compiled CSS and vendored JS.
