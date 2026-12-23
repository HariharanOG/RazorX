# RazorX: Technical Guide

An in-depth guide to how this application is built: the technologies it uses, the architecture pattern it follows, how a request travels through the system, why it's built this way, and where to learn more about each piece.

> **Quick start and day-to-day commands** are in [README.md](README.md). This document explains the *why* and the *how*.
>
> Diagrams use [Mermaid](https://mermaid.js.org/). They render on GitHub, in Visual Studio's Markdown preview, and in VS Code with the "Markdown Preview Mermaid Support" extension.

---

## Contents

1. [The big picture](#1-the-big-picture)
2. [Technology stack](#2-technology-stack)
3. [The hypermedia approach](#3-the-hypermedia-approach)
4. [Architecture: clean / onion](#4-architecture-clean--onion)
5. [Solution layout](#5-solution-layout)
6. [How everything works together](#6-how-everything-works-together)
   - [6.1 A full page request](#61-a-full-page-request)
   - [6.2 Boosted navigation](#62-boosted-navigation)
   - [6.3 An htmx fragment request](#63-an-htmx-fragment-request)
   - [6.4 Walkthrough: creating a contact](#64-walkthrough-creating-a-contact)
   - [6.5 Event-driven refresh](#65-event-driven-refresh)
   - [6.6 Validation in three places](#66-validation-in-three-places)
   - [6.7 Status codes as the contract](#67-status-codes-as-the-contract)
   - [6.8 Security: antiforgery](#68-security-antiforgery)
   - [6.9 Persistence](#69-persistence)
   - [6.10 The front-end build](#610-the-front-end-build)
   - [6.11 Styling and theming](#611-styling-and-theming)
   - [6.12 The little bit of JavaScript](#612-the-little-bit-of-javascript)
7. [Testing strategy](#7-testing-strategy)
8. [Benefits and trade-offs](#8-benefits-and-trade-offs)
9. [Conventions cheat sheet](#9-conventions-cheat-sheet)
10. [Learning resources](#10-learning-resources)
11. [Glossary](#11-glossary)

---

## 1. The big picture

This is a **server-rendered web application** that feels interactive without a client-side framework.

- The **server owns everything**: data, business rules, *and* the HTML.
- The browser receives **HTML, not JSON**. Pages are rendered by **Blazor components** on the server.
- **htmx** makes the page interactive: an attribute like `hx-get` fetches a small piece of HTML (a *fragment*) and swaps it into the page.
- The code is organised in **layers** (Domain → Application → Infrastructure → Web) so business logic stays independent of the database and the UI.

```mermaid
flowchart LR
    subgraph Browser
        HTML["HTML page<br/>+ htmx (~14 KB)<br/>+ site.js (~100 lines)"]
    end

    subgraph Server["ASP.NET Core (.NET 10)"]
        Web["Web layer<br/>Blazor components + htmx endpoints"]
        App["Application layer<br/>use cases"]
        Dom["Domain layer<br/>entities + rules"]
        Infra["Infrastructure layer<br/>EF Core"]
    end

    DB[("Database<br/>SQLite / SQL Server / PostgreSQL")]

    HTML -- "HTTP request (hx-get, hx-post, ...)" --> Web
    Web -- "HTML (full page or fragment)" --> HTML
    Web --> App --> Dom
    Infra -. implements interfaces of .-> App
    Infra --> DB
```

---

## 2. Technology stack

| Technology | Version | Role in this app |
|---|---|---|
| **.NET / ASP.NET Core** | 10 | Runtime, web server, routing, dependency injection, configuration, middleware |
| **Blazor (static SSR)** | .NET 10 | Razor components rendered to HTML on the server: full pages *and* fragments. No WebAssembly, no SignalR circuit |
| **Minimal APIs** | .NET 10 | The `/hx/...` endpoints that htmx calls. Each returns a Blazor component as HTML |
| **htmx** | 2.x | Adds interactivity through HTML attributes: AJAX requests, DOM swaps, boosted navigation, events |
| **Tailwind CSS** | 4.x | Utility-first CSS framework: all styling is classes in the markup, compiled to one small CSS file |
| **daisyUI** | 5.x | Tailwind plugin that adds component classes (`btn`, `card`, `modal`, `table`, ...) and light/dark themes |
| **Entity Framework Core** | 10 | ORM: maps C# entities to tables, runs queries, manages migrations |
| **SQLite / SQL Server / PostgreSQL** | n/a | Database. Chosen when the project is created; SQLite needs no setup |
| **xUnit v3** | 4.x | Test framework for unit and integration tests |
| **WebApplicationFactory** | .NET 10 | Runs the whole app in memory for integration tests |
| **Node.js + npm** | 18+ | Build-time only: compiles Tailwind and copies htmx into `wwwroot`. **Not** used at runtime |

What is deliberately **not** in the stack: React/Angular/Vue, jQuery, Alpine.js, a JSON API layer, client-side routing, a JavaScript bundler, Blazor Server circuits or WebAssembly.

---

## 3. The hypermedia approach

### What "hypermedia" means

The web was designed around **hypermedia**: documents (HTML) that contain the *controls* for what you can do next: links and forms. The server sends HTML; the browser renders it; the user follows a link or submits a form; the server sends new HTML. The application state lives on the server and is *represented* to the user as HTML. This idea is called **HATEOAS** (Hypermedia As The Engine Of Application State).

Classic HTML has two limits: only `<a>` and `<form>` can make requests, and every request replaces the **whole page**. **htmx removes those limits**:

- **Any element** can make a request (`hx-get`, `hx-post`, `hx-put`, `hx-patch`, `hx-delete`).
- **Any event** can trigger it (`hx-trigger="input changed delay:300ms"`).
- The response can replace **any part** of the page (`hx-target`, `hx-swap`).

### SPA vs. hypermedia

```mermaid
flowchart TB
    subgraph SPA["Typical SPA (React, Angular, ...)"]
        direction LR
        S1["Browser: JS app"] -- "GET /api/contacts" --> S2["Server: JSON API"]
        S2 -- "JSON" --> S1
        S1 --> S3["Client state, client routing,<br/>client validation, templates,<br/>build pipeline, API contracts"]
    end

    subgraph HM["Hypermedia (this app)"]
        direction LR
        H1["Browser: HTML + htmx"] -- "GET /hx/contacts/rows?q=ada" --> H2["Server: renders HTML"]
        H2 -- "HTML fragment" --> H1
        H2 --> H3["State, rules, validation,<br/>templates all on the server"]
    end
```

In a SPA you build **two applications** (a JSON API and a JavaScript client) and keep them in sync. In the hypermedia approach you build **one**: the server renders exactly the HTML the user should see.

### Why Blazor components for the HTML?

Razor components give you typed parameters, composition, IntelliSense and compile-time checking for your HTML. Here they're used purely as a **server-side templating engine**:

- The same component renders inside a full page **and** on its own as an htmx fragment.
- Static SSR means **no persistent connection** per user (unlike Blazor Server) and **no large download** (unlike Blazor WebAssembly).

---

## 4. Architecture: clean / onion

### The idea

The code is split into concentric layers. **Dependencies only point inward**: inner layers know nothing about outer layers. Business rules sit in the middle; frameworks, databases and UIs are details on the outside that can change without touching the core.

![Onion architecture: Web (outermost) contains Infrastructure, which contains Application, with Domain at the core](docs/images/onion-architecture.svg)

*Each ring may only depend on the rings inside it. The Domain at the core depends on nothing.*

Project references (who may use whom):

```mermaid
flowchart LR
    Web["RazorX.Web"] --> App["RazorX.Application"]
    Web --> Infra["RazorX.Infrastructure"]
    Infra --> App
    App --> Dom["RazorX.Domain"]

    WT["Web.Tests"] -.-> Web
    AT["Application.Tests"] -.-> App
    DT["Domain.Tests"] -.-> Dom
```

### What lives where

| Layer | Contains | Example | Depends on |
|---|---|---|---|
| **Domain** | Entities, value objects, invariants, domain exceptions | `Contact` (private setters; changes only via `Create`, `Update`, `ToggleFavorite`) | Nothing |
| **Application** | Use cases (services), DTOs, input models, validators, **ports** (interfaces) | `ContactService`, `ContactDto`, `ContactInput`, `IContactRepository`, `IUnitOfWork` | Domain |
| **Infrastructure** | Implementations of the ports using real technology | `ContactRepository`, `AppDbContext`, `AuditableEntityInterceptor`, migrations | Application |
| **Web** | Composition root, HTTP pipeline, UI | `Program.cs`, `ContactEndpoints`, `ContactsPage.razor`, `site.js` | Application (+ Infrastructure only to register it) |

### Ports and adapters (dependency inversion)

The Application layer needs to save contacts but must not depend on EF Core. So it **declares what it needs** as an interface (a *port*), and Infrastructure **provides it** (an *adapter*). `Program.cs` wires them together with dependency injection.

```mermaid
classDiagram
    direction LR
    class IContactRepository {
        <<interface>>
        GetByIdAsync()
        SearchAsync()
        EmailExistsAsync()
        Add()
        Remove()
    }
    class IUnitOfWork {
        <<interface>>
        SaveChangesAsync()
    }
    class ContactService {
        CreateAsync()
        UpdateAsync()
        DeleteAsync()
    }
    class ContactRepository
    class AppDbContext
    class InMemoryContactRepository

    ContactService --> IContactRepository : uses
    ContactService --> IUnitOfWork : uses
    ContactRepository ..|> IContactRepository : Infrastructure
    AppDbContext ..|> IUnitOfWork : Infrastructure
    InMemoryContactRepository ..|> IContactRepository : tests
    InMemoryContactRepository ..|> IUnitOfWork : tests
```

That's why `ContactService` can be unit-tested with an in-memory fake, and why switching from SQLite to PostgreSQL touches only Infrastructure.

### Vertical slices inside the Web layer

Within the Web project, code is grouped **by feature** (`Features/Contacts/`) rather than by technical type. Everything about contacts (pages, fragments, endpoints, routes, events) sits together, so adding or removing a feature is a folder-sized change.

---

## 5. Solution layout

```
RazorX/
├─ RazorX.slnx                    Solution (XML format)
├─ Directory.Build.props          Shared MSBuild settings (net10.0, nullable, implicit usings)
├─ Directory.Packages.props       Central NuGet versions
├─ global.json                    SDK version + test runner (Microsoft.Testing.Platform)
├─ .config/dotnet-tools.json      Local tools (dotnet-ef)
├─ README.md                      Getting started
├─ DOCUMENTATION.md               This guide
├─ docs/images/                   Images used by this guide
│
├─ src/
│  ├─ RazorX.Domain/
│  │  ├─ Common/                  Entity, AuditableEntity, Guard, DomainException
│  │  └─ Contacts/Contact.cs
│  ├─ RazorX.Application/
│  │  ├─ Abstractions/            IUnitOfWork
│  │  ├─ Common/                  Result<T>, ResultStatus, ValidationErrors, PagedResult<T>
│  │  ├─ Contacts/                Service, DTO, input, validator, repository port, mappings
│  │  └─ DependencyInjection.cs   AddApplication()
│  ├─ RazorX.Infrastructure/
│  │  ├─ Persistence/
│  │  │  ├─ AppDbContext.cs
│  │  │  ├─ Configurations/       One IEntityTypeConfiguration per entity
│  │  │  ├─ Interceptors/         Audit timestamps
│  │  │  ├─ Repositories/
│  │  │  ├─ Seeding/              DatabaseInitializer, SampleContacts
│  │  │  └─ Migrations/           EF Core migrations
│  │  └─ DependencyInjection.cs   AddInfrastructure(), InitializeDatabaseAsync()
│  └─ RazorX.Web/
│     ├─ Program.cs               Composition root + HTTP pipeline
│     ├─ Components/              App shell, layout, shared components, generic pages
│     ├─ Features/                Vertical slices (Contacts/) + FeatureEndpoints.cs
│     ├─ Htmx/                    Reusable htmx plumbing (headers, Fragment.Render, filters)
│     ├─ Shared/                  App conventions (toasts, modal events)
│     ├─ Styles/app.css           Tailwind entry point
│     ├─ scripts/copy-vendor.mjs  Copies htmx into wwwroot/lib
│     ├─ wwwroot/                 Static files (compiled CSS, htmx, site.js, favicon)
│     └─ package.json             Front-end build tools (Tailwind, daisyUI, htmx)
│
└─ tests/
   ├─ RazorX.Domain.Tests/        Entity rules
   ├─ RazorX.Application.Tests/   Use cases with an in-memory fake
   └─ RazorX.Web.Tests/           Whole app over HTTP (WebApplicationFactory + in-memory SQLite)
```

---

## 6. How everything works together

### 6.1 A full page request

Typing `/contacts` in the address bar (or refreshing) renders a complete HTML document.

```mermaid
sequenceDiagram
    autonumber
    actor User
    participant Browser
    participant Pipeline as ASP.NET Core pipeline
    participant Router as Blazor Router
    participant Page as ContactsPage.razor
    participant Service as ContactService
    participant Repo as ContactRepository
    participant DB as Database

    User->>Browser: open /contacts?q=ada
    Browser->>Pipeline: GET /contacts?q=ada
    Pipeline->>Router: MapRazorComponents finds @page "/contacts"
    Router->>Page: render inside MainLayout (q bound via SupplyParameterFromQuery)
    Page->>Service: SearchAsync("ada", page 1) and CountAsync()
    Service->>Repo: SearchAsync(...)
    Repo->>DB: SELECT ... WHERE ... ORDER BY ... LIMIT 10
    DB-->>Repo: rows
    Repo-->>Service: PagedResult of Contact
    Service-->>Page: PagedResult of ContactDto
    Page-->>Pipeline: HTML (App shell + layout + page + child components)
    Pipeline-->>Browser: 200 text/html
    Browser->>Browser: load app.css, htmx.min.js, site.js (fingerprinted, cached)
```

Key points:

- `App.razor` renders the `<html>` shell: the htmx config meta tag, the theme script, CSS/JS links, and `<body hx-boost="true" hx-headers="{antiforgery token}">`.
- The page component only talks to `IContactService`, never to EF Core directly.

### 6.2 Boosted navigation

Because `<body>` has `hx-boost="true"`, clicking a normal link doesn't do a full browser navigation. htmx fetches the page with AJAX, swaps the `<body>`, updates the `<title>` and pushes the URL onto history. You get SPA-like speed (no re-downloading CSS/JS, no white flash) with plain links, and the links still work if JavaScript is off.

```mermaid
sequenceDiagram
    actor User
    participant htmx
    participant Server

    User->>htmx: click a link to /contacts/42
    htmx->>Server: GET /contacts/42 with headers HX-Request and HX-Boosted
    Server-->>htmx: full HTML page (same as a normal request)
    htmx->>htmx: swap body, update title, push URL to history
    Note over htmx: CSS, JS and htmx itself are not reloaded
```

### 6.3 An htmx fragment request

Interactive pieces call endpoints under **`/hx/...`**, which return **just a component's HTML** with no layout and no `<html>`.

```mermaid
sequenceDiagram
    autonumber
    actor User
    participant Input as search input (hx-get)
    participant htmx
    participant Endpoint as ContactEndpoints.GetRows
    participant Service as ContactService
    participant Frag as Fragment.Render of ContactRows

    User->>Input: types "lov"
    Note over Input: hx-trigger "input changed delay:300ms"
    Input->>htmx: 300 ms after typing stops
    htmx->>Endpoint: GET /hx/contacts/rows?q=lov
    Endpoint->>Service: SearchAsync("lov", 1, 10)
    Service-->>Endpoint: PagedResult of ContactDto
    Endpoint->>Frag: render ContactRows with Result and Query
    Frag-->>htmx: tr rows (HTML fragment)<br/>+ HX-Replace-Url: /contacts?q=lov
    htmx->>htmx: swap into tbody (hx-target), update address bar
```

The pieces involved:

| Piece | Where | What it does |
|---|---|---|
| `hx-get`, `hx-trigger`, `hx-target` | `ContactsPage.razor` | Declares *when* to request *what* and *where* to put the result |
| `MapContactEndpoints` | `ContactEndpoints.cs` | Maps `GET /hx/contacts/rows` to a handler |
| `Fragment.Render<T>(...)` | `Htmx/Fragment.cs` | Wraps ASP.NET Core's `RazorComponentResult<T>`: renders a component to HTML with no layout |
| `Response.Htmx().ReplaceUrl(...)` | `Htmx/HtmxResponse.cs` | Sets the `HX-Replace-Url` header so refresh, share and back keep the search |

**Pages vs. fragments.** Pages are Blazor `@page` routes (`/contacts`, `/contacts/{id}`). Fragments live under `/hx` (`/hx/contacts/rows`, `/hx/contacts/{id}/row`). Keeping them apart avoids route clashes and makes it obvious from a URL what it returns.

### 6.4 Walkthrough: creating a contact

This one flow uses most of the moving parts: a modal, server-side validation with status 422, response events, toasts, and self-refreshing components.

```mermaid
sequenceDiagram
    autonumber
    actor User
    participant Page as Contacts page
    participant htmx
    participant JS as site.js
    participant EP as ContactEndpoints
    participant Svc as ContactService
    participant Dom as Contact (domain)
    participant UoW as AppDbContext

    User->>Page: click "New contact"
    Page->>htmx: hx-get /hx/contacts/new, target modal-content
    htmx->>EP: GET /hx/contacts/new
    EP-->>htmx: ContactForm (empty)
    htmx->>JS: htmx:afterSwap (target modal-content)
    JS->>Page: dialog.showModal()

    User->>htmx: submit the form with an invalid email
    htmx->>EP: POST /hx/contacts (form fields + antiforgery header)
    EP->>Svc: CreateAsync(input)
    Svc-->>EP: Result Invalid with field errors
    EP-->>htmx: 422 + ContactForm with errors
    htmx->>Page: swap the form in place (422 is configured to swap), modal stays open

    User->>htmx: fix the email and submit again
    htmx->>EP: POST /hx/contacts
    EP->>Svc: CreateAsync(input)
    Svc->>Dom: Contact.Create(...)
    Svc->>UoW: SaveChangesAsync()
    Svc-->>EP: Result Ok with ContactDto
    EP-->>htmx: 204 No Content<br/>HX-Trigger: contactsChanged, closeModal, showToast
    htmx->>JS: closeModal event, then dialog.close()
    htmx->>JS: showToast event, then "Grace Hopper was added."
    htmx->>Page: contactsChanged event (see 6.5)
```

Notice the endpoint never decides *which parts of the page* to update. It only says what happened (`contactsChanged`). That's the next pattern.

### 6.5 Event-driven refresh

Components that display contact data **subscribe to events** and re-fetch themselves:

```html
<span id="contact-count" hx-get="/hx/contacts/count"
      hx-trigger="contactsChanged from:body" hx-swap="outerHTML">24</span>
```

```mermaid
flowchart LR
    EP["Any endpoint that changes contacts"] -- "HX-Trigger: contactsChanged" --> Body["event bubbles to body"]
    Body --> Count["ContactCount<br/>GET /hx/contacts/count"]
    Body --> Rows["Table body<br/>GET /hx/contacts/rows?q=current"]
    Body --> Card["ContactCard (details page)<br/>GET /hx/contacts/ID/card"]
```

Benefits:

- **Loose coupling.** Endpoints don't know what's on screen; components don't know who changed the data.
- **Adding a new widget** that shows contact data is just one more listener, with no endpoint changes.
- Each component re-renders through the **same server code** that rendered it the first time, so there is no duplicated logic.

The event names live in one place (`ContactEvents.cs`), and are raised with `http.Response.Htmx().Trigger(ContactEvents.Changed)`.

### 6.6 Validation in three places

| Where | What | Why |
|---|---|---|
| **Inline (while typing)** | `hx-post` on the email input → `/hx/contacts/validate/email` → returns only the `FieldFeedback` element | Instant feedback (format + uniqueness) without replacing the input the user is typing in |
| **Application (on submit)** | `ContactInputValidator` (field rules) + `ContactService` (uniqueness) → `Result.Invalid(errors)` | Friendly messages for every field at once; the authoritative check |
| **Domain (always)** | `Contact.Create` / `Update` use `Guard` → `DomainException` | A safety net: an invalid `Contact` can never exist, even if a future use case forgets to validate |

The database adds a fourth line of defence: a **unique index** on `Email`.

### 6.7 Status codes as the contract

The server tells htmx what to do with each response through the **status code** and **headers**. This is configured once in `App.razor` (`htmx-config`) and handled generically in `site.js`:

| Response | Meaning | htmx / site.js behaviour | Used by |
|---|---|---|---|
| **200** + HTML | Here's the new content | Swap it into the target | Rows, row edit, favorite button, card |
| **200** + empty | Remove the target | Swap with nothing | Deleting a table row |
| **204** | Done, nothing to show | No swap; only headers act | Create / update in the modal |
| **422** + HTML | Validation failed | Swap the re-rendered form with errors | Create / update with bad input |
| **400** | Bad request / missing antiforgery token | No swap; error toast | `AntiforgeryValidationFilter` |
| **404** | Not found | No swap; warning toast from the server | Deleted-by-someone-else contacts |
| **4xx/5xx on boosted navigation** | Error page | Shown like a normal page load | Unknown URLs |

Response headers used (via `Response.Htmx()`):

| Header | Purpose | Example |
|---|---|---|
| `HX-Trigger` | Raise client events | `contactsChanged`, `closeModal`, `showToast` |
| `HX-Replace-Url` | Update the address bar without a history entry | Search box keeps `?q=` in sync |
| `HX-Location` | Navigate like a boosted link | Back to the list after deleting from the details page |
| `HX-Redirect`, `HX-Refresh`, `HX-Retarget`, `HX-Reswap` | Full redirect, reload, change target or swap | Available in `HtmxResponse`, not used by the demo |

One subtlety handled in `Program.cs`: ASP.NET Core's "status code pages" normally replaces an empty 404 with a full error page. For **htmx fragment requests** that's disabled, so a full page never gets swapped into the middle of a table.

### 6.8 Security: antiforgery

Cross-site request forgery (CSRF) is when another site tricks a logged-in user's browser into sending a request to your app. ASP.NET Core prevents it with a token pair: a cookie plus a request token that a malicious site can't read.

```mermaid
sequenceDiagram
    participant Browser
    participant App as App.razor
    participant Filter as AntiforgeryValidationFilter
    participant EP as Endpoint

    Browser->>App: GET /contacts
    App-->>Browser: Set-Cookie antiforgery cookie<br/>+ body hx-headers with RequestVerificationToken
    Note over Browser: htmx sends hx-headers with EVERY request
    Browser->>Filter: DELETE /hx/contacts/42<br/>cookie + RequestVerificationToken header
    alt token valid
        Filter->>EP: continue
        EP-->>Browser: 200
    else missing or invalid
        Filter-->>Browser: 400 + toast "session expired"
    end
```

ASP.NET Core validates automatically only for endpoints that bind a form. The filter covers **every** POST/PUT/PATCH/DELETE under `/hx`, including body-less ones like `hx-delete`.

Output is also safe by default: Razor components **HTML-encode** everything they render, which prevents cross-site scripting (XSS), and `site.js` inserts toast text with `textContent`, never `innerHTML`.

### 6.9 Persistence

```mermaid
flowchart LR
    Svc["ContactService"] -- "Add / Remove / mutate" --> Repo["ContactRepository"]
    Repo -- "stages changes" --> Ctx["AppDbContext<br/>(change tracker)"]
    Svc -- "SaveChangesAsync()" --> Ctx
    Ctx -- "SavingChanges" --> Int["AuditableEntityInterceptor<br/>stamps CreatedAtUtc / UpdatedAtUtc"]
    Int --> Ctx
    Ctx -- "one transaction" --> DB[(Database)]
```

| Concept | How it's done here |
|---|---|
| **Mapping** | Fluent configuration classes in `Configurations/` (one per entity), not attributes, so the Domain stays clean |
| **Unit of work** | Repositories only *stage* changes; the use case calls `IUnitOfWork.SaveChangesAsync()` once, and everything commits together |
| **Ids** | `Guid.CreateVersion7()` generated in the Domain: time-ordered (index-friendly) and valid before saving |
| **Audit timestamps** | A `SaveChangesInterceptor` stamps them automatically, using `TimeProvider` so tests can control time |
| **Read vs. write queries** | Searches use `AsNoTracking()` (faster); loads for updates are tracked |
| **Providers** | SQLite, SQL Server or PostgreSQL, chosen at project creation. Queries are written to work on all three |
| **Schema changes** | EF Core migrations (`dotnet ef migrations add ...`) |
| **Startup** | `Database:Initialization` = `Migrate` (Development), `None` (production default), or `EnsureCreated` (tests) |

Lifetimes: `AppDbContext`, repositories and services are **scoped** (one per HTTP request), so a single request shares one change tracker and one transaction.

### 6.10 The front-end build

Node.js is a **build-time tool only**. `dotnet build` drives it through MSBuild targets in `RazorX.Web.csproj`:

```mermaid
flowchart TD
    B["dotnet build / F5"] --> C{"SkipFrontendBuild<br/>or IDE design-time build?"}
    C -- yes --> Z["skip front-end"]
    C -- no --> N["CheckNode<br/>node --version"]
    N --> I{"package.json changed<br/>since last npm install?"}
    I -- yes --> NI["npm install"]
    I -- no --> F
    NI --> F{"markup, styles or scripts changed<br/>since last build?"}
    F -- yes --> T["npm run build<br/>Tailwind: Styles/app.css → wwwroot/css/app.css<br/>copy-vendor: htmx → wwwroot/lib/htmx"]
    F -- no --> S
    T --> S["Static web assets<br/>fingerprint + compress"]
    S --> R["App serves css/app.HASH.css etc.<br/>via MapStaticAssets"]
```

- Tailwind **scans** `Components/`, `Features/` and `wwwroot/js/` for class names and emits only the CSS you actually use.
- Generated files (`wwwroot/css/app.css`, `wwwroot/lib/`) are git-ignored and rebuilt every build.
- `@Assets["css/app.css"]` in `App.razor` resolves to the **fingerprinted** URL, so browsers can cache files forever and still pick up new versions after a deploy.
- While editing markup, run `npm run watch` (in `src/RazorX.Web`) alongside `dotnet watch`.

### 6.11 Styling and theming

- **Tailwind** utilities do the layout and spacing (`flex`, `gap-4`, `px-4`, `md:table-cell`).
- **daisyUI** supplies components and colour tokens (`btn btn-primary`, `card`, `badge`, `bg-base-100`, `text-error`).
- **Themes:** `light` (default) and `dark` (used when the OS prefers dark). The choice is stored in `localStorage` and applied by an inline script **before first paint** to avoid a flash.
- A custom `dark:` variant follows the daisyUI theme attribute, so `dark:hidden` works with the toggle, not just the OS setting.
- htmx-specific styles (request indicators, row fade-out, invalid-field borders) are in `Styles/app.css`.

### 6.12 The little bit of JavaScript

`wwwroot/js/site.js` (~100 lines, no dependencies) handles what attributes can't express:

| Feature | Trigger | Behaviour |
|---|---|---|
| Theme toggle | click `[data-theme-toggle]` | Flip `data-theme` on `<html>`, save to `localStorage` |
| Open modal | `htmx:afterSwap` into `#modal-content` | `dialog.showModal()` and focus `[autofocus]` |
| Close modal | `closeModal` event or click `[data-close-modal]` | `dialog.close()` |
| Toasts | `showToast` event (from `HX-Trigger`) | Append a daisyUI alert to `#toasts`, fade out after 4 s |
| Errors | `htmx:responseError`, `htmx:sendError` | Generic error toast (unless the server sent one) |
| Error pages | `htmx:beforeSwap` on boosted 4xx/5xx | Show the error page instead of ignoring the response |

All handlers are attached to `document` (event delegation), so they work for content htmx swaps in later without re-binding.

---

## 7. Testing strategy

```mermaid
flowchart TB
    W["Web.Tests (17)<br/>whole app over HTTP · in-memory SQLite<br/>slowest, most realistic"]
    A["Application.Tests (12)<br/>use cases with an in-memory fake"]
    D["Domain.Tests (8)<br/>entity rules · no dependencies<br/>fastest"]
    W --- A --- D
```

| Project | Tests | Technique |
|---|---|---|
| **Domain.Tests** | Invariants, normalization, behaviour of `Contact` | Plain objects, no setup |
| **Application.Tests** | Validation, uniqueness, not-found, committing | `InMemoryContactRepository` fake implements the ports |
| **Web.Tests** | Pages, fragments, status codes, `HX-*` headers, antiforgery, 404 handling | `WebApplicationFactory` boots `Program.cs` in memory; the DbContext is swapped for in-memory SQLite; `HtmxClient` mimics htmx (sends `HX-Request` and the antiforgery token) |

Running tests:

- `dotnet test` uses **Microsoft.Testing.Platform** (configured in `global.json`).
- **Visual Studio Test Explorer** uses **VSTest** through `xunit.runner.visualstudio`. Both work.

---

## 8. Benefits and trade-offs

### Benefits

| Benefit | Why |
|---|---|
| **One codebase, one language** | UI, logic and data access are all C#. There is no separate JS app, no JSON API to version, no duplicated validation |
| **Simple mental model** | Request in, HTML out. The server is the single source of truth |
| **Small, fast pages** | ~14 KB htmx + a little JS. No large framework bundle, fast first paint, good on slow devices |
| **SEO and accessibility** | Real HTML from the server; links and forms keep their native semantics |
| **Security** | No client-side business logic to tamper with; output encoding by default; antiforgery everywhere |
| **Scales like a normal website** | Static SSR is stateless per request: no per-user server memory (unlike Blazor Server circuits) |
| **Testable** | Layers can be tested independently; the whole UI can be tested over HTTP without a browser |
| **Swappable details** | Database provider, UI technology or hosting can change without touching Domain/Application |
| **Productive tooling** | Razor IntelliSense and compile errors for markup; Tailwind keeps styles next to markup |

### Trade-offs (and when to choose something else)

| Trade-off | Mitigation |
|---|---|
| Every interaction is a server round trip | Fine for typical business apps. For purely visual toggles, use CSS/daisyUI or a few lines of JS |
| Highly interactive client UIs (drawing tools, spreadsheets, offline apps) are a poor fit | Use a SPA or Blazor WebAssembly for those parts |
| More layers means more files for small features | The layers pay off as the app grows; the README checklist keeps feature work mechanical |
| Real-time multi-user updates aren't built in | Add Server-Sent Events: push a "changed" event, let components refetch (see §6.5) |
| Node.js is needed at build time | Only for Tailwind; `-p:SkipFrontendBuild=true` skips it in .NET-only steps |

---

## 9. Conventions cheat sheet

| Convention | Rule |
|---|---|
| **Files** | One type per file; folder = namespace |
| **Pages** | Blazor `@page` routes, e.g. `/contacts`, in `Features/<Feature>/Pages/` |
| **Fragments** | Components in `Features/<Feature>/Components/`, served from `/hx/<feature>/...` |
| **URLs** | Built from `<Feature>Routes` (e.g. `ContactRoutes`), never hard-coded in markup |
| **Events** | Names in `<Feature>Events`; raise with `Response.Htmx().Trigger(...)`; listen with `hx-trigger="name from:body"` |
| **Responses** | 200 + HTML to swap, 204 for headers only, 422 + form for validation errors, 404 + toast when missing |
| **Use cases** | Return `Result<T>`; never throw for expected failures |
| **Entities** | Private setters; change state through methods; validate with `Guard` |
| **Persistence** | Repositories stage changes; services call `IUnitOfWork.SaveChangesAsync()` once |
| **Styling** | Tailwind utilities + daisyUI components in markup; custom CSS only in `Styles/app.css` |
| **JavaScript** | Only in `site.js`, via event delegation; prefer htmx attributes or CSS first |
| **Comments** | XML doc comments on every class and member; header comment on every component |

Step-by-step instructions for adding a feature are in [README.md](README.md#adding-a-feature-checklist).

---

## 10. Learning resources

Start with the ⭐ items; they give the most understanding per hour.

### Hypermedia and htmx

- ⭐ [Hypermedia Systems](https://hypermedia.systems/): free online book by the creators of htmx. The best introduction to the approach used here.
- ⭐ [htmx documentation](https://htmx.org/docs/): core concepts (triggers, targets, swaps, boosting, events).
- [htmx reference](https://htmx.org/reference/): every attribute, header, event and config option.
- [htmx examples](https://htmx.org/examples/): active search, click-to-edit, infinite scroll, inline validation, and more (many are used in this app).
- [htmx essays](https://htmx.org/essays/): the reasoning behind hypermedia, HATEOAS and locality of behaviour.
- [Fielding's dissertation, chapter 5 (REST)](https://ics.uci.edu/~fielding/pubs/dissertation/rest_arch_style.htm): the original definition of REST and hypermedia constraints.

### ASP.NET Core and Blazor

- ⭐ [ASP.NET Core Blazor overview](https://learn.microsoft.com/aspnet/core/blazor/)
- ⭐ [Blazor render modes](https://learn.microsoft.com/aspnet/core/blazor/components/render-modes): explains static SSR (what this app uses) vs. interactive modes.
- [Razor components](https://learn.microsoft.com/aspnet/core/blazor/components/): parameters, composition, `@code`, lifecycle.
- [Minimal APIs overview](https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis/overview)
- [Dependency injection in ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/dependency-injection)
- [Middleware](https://learn.microsoft.com/aspnet/core/fundamentals/middleware/): how the request pipeline in `Program.cs` works.
- [Configuration](https://learn.microsoft.com/aspnet/core/fundamentals/configuration/) and [Options pattern](https://learn.microsoft.com/aspnet/core/fundamentals/configuration/options)
- [Static files / MapStaticAssets](https://learn.microsoft.com/aspnet/core/fundamentals/static-files)
- [Prevent CSRF (antiforgery)](https://learn.microsoft.com/aspnet/core/security/anti-request-forgery)

### Entity Framework Core

- ⭐ [EF Core overview](https://learn.microsoft.com/ef/core/)
- [Migrations](https://learn.microsoft.com/ef/core/managing-schemas/migrations/)
- [Creating and configuring a model (Fluent API)](https://learn.microsoft.com/ef/core/modeling/)
- [Interceptors](https://learn.microsoft.com/ef/core/logging-events-diagnostics/interceptors)
- [Tracking vs. no-tracking queries](https://learn.microsoft.com/ef/core/querying/tracking)
- [Database providers](https://learn.microsoft.com/ef/core/providers/)
- [EF Core tools reference (dotnet ef)](https://learn.microsoft.com/ef/core/cli/dotnet)

### Tailwind CSS and daisyUI

- ⭐ [Tailwind CSS documentation](https://tailwindcss.com/docs): start with "Styling with utility classes".
- [Tailwind: detecting classes in source files](https://tailwindcss.com/docs/detecting-classes-in-source-files): why `@source` is in `app.css`.
- ⭐ [daisyUI components](https://daisyui.com/components/): every component class with examples.
- [daisyUI themes](https://daisyui.com/docs/themes/)

### Architecture

- ⭐ [Common web application architectures (Microsoft)](https://learn.microsoft.com/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures): clean architecture in .NET terms.
- [The Clean Architecture (Robert C. Martin)](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html)
- [The Onion Architecture (Jeffrey Palermo)](https://jeffreypalermo.com/2008/07/the-onion-architecture-part-1/)
- [Hexagonal architecture / ports and adapters (Alistair Cockburn)](https://alistair.cockburn.us/hexagonal-architecture/)
- [Vertical slice architecture (Jimmy Bogard)](https://www.jimmybogard.com/vertical-slice-architecture/)

### Testing

- ⭐ [Integration tests in ASP.NET Core](https://learn.microsoft.com/aspnet/core/test/integration-tests): `WebApplicationFactory`.
- [xUnit.net](https://xunit.net/): docs for xUnit v3.
- [Unit testing best practices for .NET](https://learn.microsoft.com/dotnet/core/testing/unit-testing-best-practices)
- [Microsoft.Testing.Platform](https://learn.microsoft.com/dotnet/core/testing/microsoft-testing-platform-intro)

### Tooling

- [Central Package Management](https://learn.microsoft.com/nuget/consume-packages/central-package-management): `Directory.Packages.props`.
- [Directory.Build.props](https://learn.microsoft.com/visualstudio/msbuild/customize-by-directory)
- [Custom templates for dotnet new](https://learn.microsoft.com/dotnet/core/tools/custom-templates): how this project's template works.
- [MDN: the dialog element](https://developer.mozilla.org/docs/Web/HTML/Element/dialog): the native modal used by the shared modal.

---

## 11. Glossary

| Term | Meaning |
|---|---|
| **Hypermedia** | Documents (HTML) that contain the controls (links, forms, htmx attributes) for what the user can do next |
| **HATEOAS** | Hypermedia As The Engine Of Application State: the server drives the app by sending HTML that contains the available actions |
| **Fragment / partial** | A piece of HTML (not a full page) returned for htmx to swap into the page |
| **Swap** | htmx replacing part of the page with a response (`innerHTML`, `outerHTML`, `beforeend`, ...) |
| **Target** | The element a response is swapped into (`hx-target`) |
| **Boost** | `hx-boost`: turning normal links and forms into AJAX requests that swap the body |
| **Static SSR** | Blazor static server-side rendering: components render HTML once per request, with no live connection |
| **Composition root** | The single place (`Program.cs`) where all layers are wired together with DI |
| **Port / adapter** | An interface the inner layer needs (port) and the outer layer's implementation of it (adapter) |
| **Use case** | One thing the app can do, e.g. "create a contact"; a method on an application service |
| **DTO** | Data Transfer Object: a simple read model passed to the UI instead of the entity |
| **Invariant** | A rule that must always hold for an entity, e.g. "email is required and lower-case" |
| **Unit of work** | Batching all changes of a request into one commit (`SaveChangesAsync`) |
| **Migration** | A versioned, code-generated database schema change |
| **Fingerprinting** | Adding a content hash to a file name (`app.8wo2e3sp7w.css`) so it can be cached forever |
| **CSRF** | Cross-Site Request Forgery; prevented here with antiforgery tokens |
