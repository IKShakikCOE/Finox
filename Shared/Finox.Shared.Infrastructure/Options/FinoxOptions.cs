using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Finox.Shared.Infrastructure.Options;

public sealed class GeminiOptions
{
    public const string SectionName = "Gemini";

    public string ApiKey { get; set; } = string.Empty;
    public string KeyName { get; set; } = "finox";

    [Required]
    public string Model { get; set; } = "gemini-3.5-flash-lite";
}

public sealed class CrawlerOptions
{
    public const string SectionName = "Crawler";

    public bool Enabled { get; set; }
}

public sealed class WebhookOptions
{
    public const string SectionName = "Webhook";

    public string Secret { get; set; } = string.Empty;
}

public sealed class KeycloakSettingsOptions
{
    public const string SectionName = "Keycloak";

    public string BaseUrl { get; set; } = string.Empty;

    [Required]
    public string Realm { get; set; } = "finox";

    [Required]
    public string ClientId { get; set; } = "finox-app";

    public string Audience { get; set; } = "account";
    public bool RequireHttpsMetadata { get; set; } = true;
}

public static class FinoxOptionsExtensions
{
    /// <summary>
    /// Binds and validates core strongly-typed configuration sections at startup (fail-fast).
    /// </summary>
    public static IServiceCollection AddFinoxCoreOptions(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<GeminiOptions>()
            .Bind(configuration.GetSection(GeminiOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<CrawlerOptions>()
            .Bind(configuration.GetSection(CrawlerOptions.SectionName))
            .ValidateOnStart();

        services.AddOptions<WebhookOptions>()
            .Bind(configuration.GetSection(WebhookOptions.SectionName))
            .ValidateOnStart();

        services.AddOptions<KeycloakSettingsOptions>()
            .Bind(configuration.GetSection(KeycloakSettingsOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(o => string.IsNullOrWhiteSpace(o.BaseUrl) || Uri.TryCreate(o.BaseUrl, UriKind.Absolute, out _),
                "Keycloak:BaseUrl must be a valid absolute URL when configured.")
            .ValidateOnStart();

        return services;
    }
}
