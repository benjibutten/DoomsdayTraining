using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DoomsdayTraining.Domain.Study;
using Microsoft.JSInterop;

namespace DoomsdayTraining.Web;

internal sealed class HistoryData
{
    public Guid Token { get; set; }
    public List<Attempt> Pending { get; set; } = [];
    public HistorySnapshot Snapshot { get; set; } = new("", []);
}

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(HistoryData))]
[JsonSerializable(typeof(Attempt[]))]
[JsonSerializable(typeof(HistorySnapshot))]
internal partial class HistoryJson : JsonSerializerContext;

public sealed class HistoryStore
{
    private const string Key = "doomsday.history.v1";
    private readonly IJSInProcessRuntime js;
    private readonly HttpClient http;
    private readonly SemaphoreSlim sync = new(1);
    private HistoryData data = new();

    public bool Enabled => data.Token != Guid.Empty;
    public bool Unavailable { get; private set; }
    public bool Offline { get; private set; }
    public int Pending => data.Pending.Count;
    public string Code => data.Snapshot.Code;
    public Attempt[] Recent => data.Pending.AsEnumerable().Reverse().Concat(data.Snapshot.Recent)
        .DistinctBy(a => a.Id).Take(200).ToArray();
    public Topic? Suggested => TrainingHistory.Recommend(Recent);

    public HistoryStore(IJSRuntime runtime, HttpClient http)
    {
        js = (IJSInProcessRuntime)runtime;
        this.http = http;
        try
        {
            var json = js.Invoke<string?>("localStorage.getItem", Key);
            if (json != null && JsonSerializer.Deserialize(json, HistoryJson.Default.HistoryData)
                is { Pending: not null, Snapshot.Recent: not null } saved)
                data = saved;
        }
        catch (JSException) { Unavailable = true; }
        catch (JsonException) { Unavailable = true; }
    }

    private void Save()
    {
        try
        {
            js.InvokeVoid("localStorage.setItem", Key, JsonSerializer.Serialize(data, HistoryJson.Default.HistoryData));
            Unavailable = false;
        }
        catch (JSException) { Unavailable = true; }
    }

    public async Task Enable()
    {
        if (Enabled) return;
        data.Token = Guid.NewGuid();
        Save();
        if (Unavailable) data.Token = Guid.Empty;
        else await Refresh();
    }

    public void Record(Topic topic, Activity activity, bool correct, bool assisted = false,
        string? questionId = null, double? seconds = null)
    {
        if (!Enabled) return;
        var attempt = new Attempt(Guid.NewGuid(), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            topic, activity, correct, assisted, questionId,
            seconds is >= 0 and <= 3600 ? (int)Math.Round(seconds.Value) : null);
        data.Pending.Add(attempt);
        Save();
        // Keep practice responsive even when the network is down.
        _ = Synchronize(refresh: false);
    }

    public Task Refresh() => Synchronize(refresh: true);
    public Task Delete() => Synchronize(refresh: false, delete: true);

    private async Task Synchronize(bool refresh, bool delete = false)
    {
        if (!Enabled || (!refresh && !delete && sync.CurrentCount == 0)) return;
        await sync.WaitAsync();
        try
        {
            if (!Enabled) return;
            if (delete)
            {
                using var response = await Send(HttpMethod.Delete);
                js.InvokeVoid("localStorage.removeItem", Key);
                data = new();
                Offline = false;
                return;
            }
            if (refresh)
            {
                using var response = await Send(HttpMethod.Get);
                var snapshot = await response.Content.ReadFromJsonAsync(HistoryJson.Default.HistorySnapshot);
                if (snapshot is { Recent: not null }) data.Snapshot = snapshot;
                Save();
            }
            while (data.Pending.Count > 0)
            {
                var batch = data.Pending.Take(50).ToArray();
                using var response = await Send(HttpMethod.Post, batch);
                data.Snapshot = data.Snapshot with { Recent = Recent };
                data.Pending.RemoveRange(0, batch.Length);
                Save();
            }
            Offline = false;
        }
        catch (HttpRequestException) { Offline = true; }
        catch (OperationCanceledException) { Offline = true; }
        catch (JsonException) { Offline = true; }
        catch (JSException) { Unavailable = true; }
        finally { sync.Release(); }
    }

    private async Task<HttpResponseMessage> Send(HttpMethod method, Attempt[]? batch = null)
    {
        using var request = new HttpRequestMessage(method, "api/history");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", data.Token.ToString("N"));
        if (batch != null) request.Content = JsonContent.Create(batch, HistoryJson.Default.AttemptArray);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        var response = await http.SendAsync(request, timeout.Token);
        if (!response.IsSuccessStatusCode)
        {
            response.Dispose();
            throw new HttpRequestException();
        }
        return response;
    }
}
