using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.JSInterop;

namespace LangNotebook.Service;

public sealed class AiProfile
{
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
}

public sealed class AiSettings
{
    public string ProviderId { get; set; } = AiProviders.AnthropicId;

    // When true the keys live in sessionStorage only and are gone once the tab is closed.
    public bool KeepKeysForSession { get; set; }

    // Set once the learner has read what is sent where, before the first review.
    public bool NoticeAccepted { get; set; }

    // One profile per provider, so switching back doesn't mean pasting a key again.
    public Dictionary<string, AiProfile> Profiles { get; set; } = new();

    public AiProfile ProfileFor(string providerId)
    {
        if (!Profiles.TryGetValue(providerId, out var profile))
            Profiles[providerId] = profile = new AiProfile();
        return profile;
    }
}

[JsonSerializable(typeof(AiSettings))]
[JsonSerializable(typeof(Dictionary<string, string>))]
internal partial class AiSettingsJsonContext : JsonSerializerContext
{
}

// Kept in localStorage rather than the SQLite settings table so keys never end up in a JSON or .db backup.
public sealed class AiSettingsStore(IJSRuntime js)
{
    private const string StorageKey = "lang-notebook.ai-settings";
    private const string SessionKeysKey = "lang-notebook.ai-session-keys";
    private const string LegacyAnthropicKey = "lang-notebook.anthropic-api-key";

    public async Task<AiSettings> LoadAsync()
    {
        var json = await js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                var stored = JsonSerializer.Deserialize(json, AiSettingsJsonContext.Default.AiSettings) ?? new AiSettings();
                if (stored.KeepKeysForSession)
                    await RestoreSessionKeysAsync(stored);
                return stored;
            }
            catch (JsonException)
            {
                return new AiSettings();
            }
        }

        var settings = new AiSettings();
        var legacyKey = await js.InvokeAsync<string?>("localStorage.getItem", LegacyAnthropicKey);
        if (string.IsNullOrEmpty(legacyKey))
            return settings;
        settings.ProfileFor(AiProviders.AnthropicId).ApiKey = legacyKey;
        await SaveAsync(settings);
        await js.InvokeVoidAsync("localStorage.removeItem", LegacyAnthropicKey);
        return settings;
    }

    public async Task<bool> NoticeAcceptedAsync() => (await LoadAsync()).NoticeAccepted;

    public async Task AcceptNoticeAsync()
    {
        var settings = await LoadAsync();
        settings.NoticeAccepted = true;
        await SaveAsync(settings);
    }

    public async Task SaveAsync(AiSettings settings)
    {
        if (!settings.KeepKeysForSession)
        {
            await js.InvokeVoidAsync("sessionStorage.removeItem", SessionKeysKey);
            await js.InvokeVoidAsync("localStorage.setItem", StorageKey,
                JsonSerializer.Serialize(settings, AiSettingsJsonContext.Default.AiSettings));
            return;
        }

        // Keys go to sessionStorage; the copy in localStorage keeps the provider and model but no key.
        var keys = settings.Profiles.Where(x => !string.IsNullOrEmpty(x.Value.ApiKey))
            .ToDictionary(x => x.Key, x => x.Value.ApiKey);
        await js.InvokeVoidAsync("sessionStorage.setItem", SessionKeysKey,
            JsonSerializer.Serialize(keys, AiSettingsJsonContext.Default.DictionaryStringString));
        var withoutKeys = new AiSettings
        {
            ProviderId = settings.ProviderId, KeepKeysForSession = true, NoticeAccepted = settings.NoticeAccepted
        };
        foreach (var (id, profile) in settings.Profiles)
            withoutKeys.Profiles[id] = new AiProfile { Model = profile.Model, BaseUrl = profile.BaseUrl };
        await js.InvokeVoidAsync("localStorage.setItem", StorageKey,
            JsonSerializer.Serialize(withoutKeys, AiSettingsJsonContext.Default.AiSettings));
    }

    private async Task RestoreSessionKeysAsync(AiSettings settings)
    {
        var json = await js.InvokeAsync<string?>("sessionStorage.getItem", SessionKeysKey);
        if (string.IsNullOrEmpty(json))
            return;
        try
        {
            var keys = JsonSerializer.Deserialize(json, AiSettingsJsonContext.Default.DictionaryStringString) ?? new();
            foreach (var (id, key) in keys)
                settings.ProfileFor(id).ApiKey = key;
        }
        catch (JsonException)
        {
            // An unreadable session entry only means the keys must be entered again.
        }
    }
}
