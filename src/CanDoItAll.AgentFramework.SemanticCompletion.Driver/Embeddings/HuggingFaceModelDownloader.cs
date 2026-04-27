namespace CanDoItAll.AgentFramework.SemanticCompletion.Driver.Embeddings;

public sealed class HuggingFaceModelDownloader
{
    private readonly HttpClient _httpClient;

    public HuggingFaceModelDownloader(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async ValueTask<IReadOnlyList<string>> DownloadAsync(
        HuggingFaceModelDownloadOptions options,
        string? token,
        CancellationToken cancellationToken = default)
    {
        var downloadedFiles = new List<string>();

        foreach (var file in options.Files)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var outputPath = Path.Combine(options.OutputDirectory, file.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);

            if (File.Exists(outputPath) && new FileInfo(outputPath).Length > 0)
            {
                downloadedFiles.Add(outputPath);
                continue;
            }

            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                BuildResolveUri(options.RepositoryId, options.Revision, file));
            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }

            using var response = await _httpClient.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var source = await response.Content.ReadAsStreamAsync(cancellationToken);
            await using var target = File.Create(outputPath);
            await source.CopyToAsync(target, cancellationToken);
            downloadedFiles.Add(outputPath);
        }

        return downloadedFiles;
    }

    private static Uri BuildResolveUri(string repositoryId, string revision, string file)
    {
        var escapedRepository = repositoryId.Trim().Replace(" ", "%20", StringComparison.Ordinal);
        var escapedFile = file.TrimStart('/').Replace(" ", "%20", StringComparison.Ordinal);
        return new Uri($"https://huggingface.co/{escapedRepository}/resolve/{revision}/{escapedFile}");
    }
}
