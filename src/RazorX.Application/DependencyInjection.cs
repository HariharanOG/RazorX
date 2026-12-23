using Microsoft.Extensions.DependencyInjection;
using RazorX.Application.Contacts;

namespace RazorX.Application;

/// <summary>
/// Registers the Application layer's services with the DI container.
/// </summary>
/// <remarks>
/// Each layer owns its own registration method so <c>Program.cs</c> stays a short list of
/// <c>AddX()</c> calls. When you add a new use case/service, register it here.
/// </remarks>
public static class DependencyInjection
{
    /// <summary>Adds all application services (use cases). Called once from the Web composition root.</summary>
    /// <param name="services">The service collection to add to.</param>
    /// <returns>The same <paramref name="services"/> instance, for chaining.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Scoped = one instance per HTTP request, matching the DbContext lifetime underneath.
        services.AddScoped<IContactService, ContactService>();
        return services;
    }
}
