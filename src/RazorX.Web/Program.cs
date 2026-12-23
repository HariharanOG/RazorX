// =====================================================================================================
// RazorX.Web entry point and composition root
// -----------------------------------------------------------------------------------------------------
// This is the only place that knows about every layer: it wires Application + Infrastructure into DI,
// builds the HTTP pipeline, maps pages and htmx endpoints, and prepares the database.
//
// Request flow:
//   Full page    GET /contacts          -> MapRazorComponents -> Blazor page (static SSR) -> full HTML
//   Fragment     GET/POST/... /hx/...   -> MapFeatureEndpoints -> minimal API -> Blazor component HTML
// =====================================================================================================

using Microsoft.AspNetCore.Diagnostics;
using RazorX.Application;
using RazorX.Infrastructure;
using RazorX.Web.Components;
using RazorX.Web.Features;
using RazorX.Web.Htmx;

var builder = WebApplication.CreateBuilder(args);

// ---- Services ---------------------------------------------------------------------------------------

// Each layer registers its own services.
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Static server-side rendering only: no interactive (SignalR / WebAssembly) render modes and no
// blazor.web.js. htmx provides all interactivity. Also registers antiforgery services.
builder.Services.AddRazorComponents();

var app = builder.Build();

// ---- HTTP pipeline (order matters) ------------------------------------------------------------------

if (!app.Environment.IsDevelopment())
{
    // Unhandled exceptions re-execute /Error (Components/Pages/Error.razor).
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. See https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// Empty error responses (e.g. 404 for an unknown URL) re-execute /not-found to show a friendly page.
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

// ...except for htmx fragment requests. Those must get their real status code and (empty or partial)
// body, never a full re-executed page that would be swapped into the middle of the current page.
// Must run after UseStatusCodePages, which is what adds IStatusCodePagesFeature.
app.Use((context, next) =>
{
    if (context.Request.IsHtmxFragmentRequest() && context.Features.Get<IStatusCodePagesFeature>() is { } statusCodePages)
    {
        statusCodePages.Enabled = false;
    }

    return next(context);
});

app.UseHttpsRedirection();

// Validates antiforgery tokens for endpoints that bind forms. AntiforgeryValidationFilter extends
// this to every unsafe /hx request (see Features/FeatureEndpoints.cs).
app.UseAntiforgery();

// ---- Endpoints --------------------------------------------------------------------------------------

app.MapStaticAssets();                 // wwwroot files, fingerprinted and compressed at build time
app.MapRazorComponents<App>();         // full pages: every @page component
app.MapFeatureEndpoints();             // htmx fragment endpoints under /hx

// ---- Startup tasks ----------------------------------------------------------------------------------

// Migrate / seed according to the "Database" appsettings section (Development: migrate + seed).
await app.Services.InitializeDatabaseAsync();

app.Run();
