using System.Text.Json;
using System.Text.Json.Serialization;
using DoomsdayTraining.Domain.Study;
using Microsoft.JSInterop;

namespace DoomsdayTraining.Web;

// The course works without an account, including when storage is disabled.
public sealed class StudyStore(IJSRuntime js)
{
    private const string Key = "doomsday.course.v1";
    public StudyProgress Progress { get; private set; } = new();
    public bool Temporary { get; private set; }
    private bool loaded;

    public async Task Load()
    {
        if (loaded) return;
        try
        {
            var json = await js.InvokeAsync<string?>("localStorage.getItem", Key);
            if (json is not null && JsonSerializer.Deserialize(json, StudyJson.Default.StudyProgress) is { Reviews: not null } saved)
                Progress = saved;
        }
        catch (JSException) { Temporary = true; }
        catch (JsonException) { Temporary = true; }
        loaded = true;
    }

    public async Task Save()
    {
        if (Temporary) return;
        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", Key, JsonSerializer.Serialize(Progress, StudyJson.Default.StudyProgress));
        }
        catch (JSException) { Temporary = true; }
    }
}

[JsonSerializable(typeof(StudyProgress))]
internal partial class StudyJson : JsonSerializerContext;
