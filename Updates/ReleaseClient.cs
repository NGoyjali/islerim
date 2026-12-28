using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace TodoApp.Updates;

public record AppRelease(Version Version, Uri Download, long Size, string Sha256);

public partial class ReleaseClient(Uri releases)
{
    private const string InfoName = "surum.json";
    private const string AssetName = "Islerim.zip";
    private const string ExeName = "Islerim.exe";
    private const long MaxSize = 500L * 1024 * 1024;

    private static readonly HttpClient Http = CreateClient();

    public async Task<AppRelease?> GetNewerAsync(Version current, CancellationToken cancellation = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        using var response = await Http.GetAsync(new Uri(releases, $"latest/download/{InfoName}"), timeout.Token);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        var info = JsonSerializer.Deserialize<ReleaseInfo>(await response.Content.ReadAsStringAsync(timeout.Token));
        if (info is not { Size: > 0 and <= MaxSize, Sha256: { } sha256 }
            || !HashPattern().IsMatch(sha256)
            || !Version.TryParse(info.Version, out var version))
            throw new InvalidDataException("Yeni versiyanın məlumatı düzgün deyil.");

        return version <= current
            ? null
            : new AppRelease(version, new Uri(releases, $"download/v{version}/{AssetName}"), info.Size, sha256);
    }

    public async Task<string> DownloadAsync(AppRelease release, string folder, IProgress<int> progress)
    {
        if (Directory.Exists(folder))
            Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);

        var zipPath = Path.Combine(folder, AssetName);
        await SaveAsync(release, zipPath, progress);
        return await Task.Run(() =>
        {
            using (var zip = File.OpenRead(zipPath))
            {
                if (!Convert.ToHexString(SHA256.HashData(zip)).Equals(release.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Yüklənən fayl zədələnib.");
            }

            var exePath = Path.Combine(folder, ExeName);
            using (var archive = ZipFile.OpenRead(zipPath))
            {
                var entry = archive.GetEntry(ExeName) ?? throw new InvalidDataException("Yüklənən faylda proqram yoxdur.");
                entry.ExtractToFile(exePath, true);
            }
            File.Delete(zipPath);
            return exePath;
        });
    }

    private static async Task SaveAsync(AppRelease release, string path, IProgress<int> progress)
    {
        using var response = await Http.GetAsync(release.Download, HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();
        await using var source = await response.Content.ReadAsStreamAsync();
        await using var target = File.Create(path);
        var buffer = new byte[128 * 1024];
        long total = 0;
        var shown = -1;
        while (true)
        {
            using var stall = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            var read = await source.ReadAsync(buffer, stall.Token);
            if (read == 0)
                break;

            total += read;
            if (total > release.Size)
                throw new InvalidDataException("Yüklənən faylın ölçüsü düz gəlmir.");
            await target.WriteAsync(buffer.AsMemory(0, read));

            var percent = (int)(total * 100 / release.Size);
            if (percent != shown)
                progress.Report(shown = percent);
        }
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = Timeout.InfiniteTimeSpan, MaxResponseContentBufferSize = 64 * 1024 };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Islerim");
        return client;
    }

    [GeneratedRegex("^[0-9a-fA-F]{64}$")]
    private static partial Regex HashPattern();

    private record ReleaseInfo(
        [property: JsonPropertyName("version")] string? Version,
        [property: JsonPropertyName("size")] long Size,
        [property: JsonPropertyName("sha256")] string? Sha256);
}
