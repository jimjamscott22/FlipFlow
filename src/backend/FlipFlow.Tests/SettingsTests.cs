using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FlipFlow.Application.Contracts.Settings;
using FlipFlow.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace FlipFlow.Tests;

public sealed class SettingsTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), "flipflow-settings-" + Guid.NewGuid().ToString("N"));
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public async Task Settings_start_with_configured_defaults_and_saved_values_survive_restart()
    {
        AppSettingsDto saved;
        using (var factory = CreateFactory(defaultModel: "configured-model"))
        using (var client = factory.CreateClient())
        {
            var defaults = await client.GetFromJsonAsync<AppSettingsDto>("/api/settings", JsonOptions);
            Assert.NotNull(defaults);
            Assert.Equal("configured-model", defaults.LmStudioModel);
            Assert.Equal("USD", defaults.Currency);
            Assert.Equal("en-US", defaults.Locale);
            Assert.Equal(PhotoRetentionMode.Keep, defaults.PhotoRetentionMode);

            var changes = defaults with
            {
                LmStudioBaseUrl = "http://192.168.1.20:1234/",
                LmStudioModel = "",
                LmStudioTimeoutSeconds = 90,
                LmStudioMaxImages = 3,
                DefaultPickupNote = " Meet near the library. ",
                Currency = "cad",
                Locale = "en-ca",
                PhotoRetentionMode = PhotoRetentionMode.Archive,
                PhotoRetentionDays = 30
            };
            using var response = await client.PutAsJsonAsync("/api/settings", changes, JsonOptions);
            response.EnsureSuccessStatusCode();
            saved = (await response.Content.ReadFromJsonAsync<AppSettingsDto>(JsonOptions))!;
            Assert.Equal(changes with
            {
                LmStudioBaseUrl = "http://192.168.1.20:1234",
                DefaultPickupNote = "Meet near the library.",
                Currency = "CAD",
                Locale = "en-CA"
            }, saved);
        }

        using var restarted = CreateFactory(defaultModel: "another-model");
        using var restartedClient = restarted.CreateClient();
        Assert.Equal(saved, await restartedClient.GetFromJsonAsync<AppSettingsDto>("/api/settings", JsonOptions));
    }

    [Fact]
    public async Task Invalid_or_incomplete_updates_leave_settings_unchanged()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var before = await client.GetFromJsonAsync<AppSettingsDto>("/api/settings", JsonOptions);
        Assert.NotNull(before);

        using var incomplete = await client.PutAsJsonAsync("/api/settings", new { currency = "CAD" });
        Assert.Equal(HttpStatusCode.BadRequest, incomplete.StatusCode);

        using var invalid = await client.PutAsJsonAsync("/api/settings", before with
        {
            LmStudioBaseUrl = "file:///example",
            PhotoRetentionDays = 0,
            PhotoRetentionMode = (PhotoRetentionMode)99
        }, JsonOptions);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(before, await client.GetFromJsonAsync<AppSettingsDto>("/api/settings", JsonOptions));
    }

    [Fact]
    public void Settings_migration_matches_the_model()
    {
        using var fixture = new SqliteDbFixture();
        using var context = fixture.CreateContext();
        Assert.False(context.Database.HasPendingModelChanges());
        Assert.Equal(1, context.AppSettings.Single().Id);
    }

    private WebApplicationFactory<Program> CreateFactory(string defaultModel = "")
    {
        Directory.CreateDirectory(_tempDir);
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={Path.Combine(_tempDir, "test.db")}");
            builder.UseSetting("AppSettings:LmStudioModel", defaultModel);
            builder.UseSetting("Access:Passcode", "");
            builder.UseSetting("DemoData:Enabled", "false");
        });
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }
}
