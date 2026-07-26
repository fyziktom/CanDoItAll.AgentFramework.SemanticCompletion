namespace CanDoItAll.AgentFramework.SemanticCompletion.Onnx;

public sealed class HuggingFaceModelDownloader
{
    private readonly HttpClient _httpClient;

    public HuggingFaceModelDownloader(HttpClient httpClient)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        _httpClient = httpClient;
    }

    public async ValueTask<IReadOnlyList<string>> DownloadAsync(
        HuggingFaceModelDownloadOptions options,
        string? token,
        CancellationToken cancellationToken = default)
    {
        var downloads = ValidateAndResolveDownloads(options);
        var downloadedFiles = new List<string>(downloads.Count);

        foreach (var download in downloads)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var outputDirectory = Path.GetDirectoryName(download.OutputPath)!;
            Directory.CreateDirectory(outputDirectory);

            if (File.Exists(download.OutputPath)
                && new FileInfo(download.OutputPath).Length > 0)
            {
                downloadedFiles.Add(download.OutputPath);
                continue;
            }

            var temporaryPath = Path.Combine(
                outputDirectory,
                $".{Path.GetFileName(download.OutputPath)}.{Guid.NewGuid():N}.tmp");
            try
            {
                using var request = new HttpRequestMessage(
                    HttpMethod.Get,
                    BuildResolveUri(
                        options.RepositoryId,
                        options.Revision,
                        download.RepositoryFile));
                if (!string.IsNullOrWhiteSpace(token))
                {
                    request.Headers.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                }

                using var response = await _httpClient.SendAsync(
                    request,
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken).ConfigureAwait(false);
                response.EnsureSuccessStatusCode();

                await using var source = await response.Content
                    .ReadAsStreamAsync(cancellationToken)
                    .ConfigureAwait(false);
                await using (var target = new FileStream(
                    temporaryPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    bufferSize: 81920,
                    FileOptions.Asynchronous | FileOptions.SequentialScan))
                {
                    await source.CopyToAsync(target, cancellationToken)
                        .ConfigureAwait(false);
                    await target.FlushAsync(cancellationToken)
                        .ConfigureAwait(false);
                }

                File.Move(temporaryPath, download.OutputPath, overwrite: true);
                downloadedFiles.Add(download.OutputPath);
            }
            finally
            {
                TryDeleteTemporaryFile(temporaryPath);
            }
        }

        return downloadedFiles;
    }

    private static IReadOnlyList<ResolvedDownload> ValidateAndResolveDownloads(
        HuggingFaceModelDownloadOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.RepositoryId);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.Revision);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.OutputDirectory);

        if (options.Files is not { Count: > 0 })
        {
            throw new ArgumentException(
                "At least one model file must be specified.",
                nameof(options));
        }

        var outputRoot = Path.GetFullPath(options.OutputDirectory);
        var downloads = new List<ResolvedDownload>(options.Files.Count);
        foreach (var repositoryFile in options.Files)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(repositoryFile);
            if (Path.IsPathRooted(repositoryFile))
            {
                throw new ArgumentException(
                    $"Model file path '{repositoryFile}' must be relative.",
                    nameof(options));
            }

            var platformRelativePath = repositoryFile
                .Replace('/', Path.DirectorySeparatorChar)
                .Replace('\\', Path.DirectorySeparatorChar);
            var outputPath = Path.GetFullPath(
                Path.Combine(outputRoot, platformRelativePath));
            var relativeToRoot = Path.GetRelativePath(outputRoot, outputPath);
            if (relativeToRoot == "."
                || Path.IsPathRooted(relativeToRoot)
                || relativeToRoot == ".."
                || relativeToRoot.StartsWith(
                    $"..{Path.DirectorySeparatorChar}",
                    StringComparison.Ordinal))
            {
                throw new ArgumentException(
                    $"Model file path '{repositoryFile}' escapes the output directory.",
                    nameof(options));
            }

            downloads.Add(new ResolvedDownload(
                repositoryFile.Replace('\\', '/'),
                outputPath));
        }

        return downloads.AsReadOnly();
    }

    private static void TryDeleteTemporaryFile(string temporaryPath)
    {
        try
        {
            File.Delete(temporaryPath);
        }
        catch (IOException)
        {
            // Preserve the download exception. A later run never treats the
            // uniquely named temporary file as the requested model asset.
        }
        catch (UnauthorizedAccessException)
        {
            // Preserve the download exception for the caller.
        }
    }

    private static Uri BuildResolveUri(
        string repositoryId,
        string revision,
        string file)
    {
        var escapedRepository = repositoryId.Trim().Replace(" ", "%20", StringComparison.Ordinal);
        var escapedFile = file.TrimStart('/').Replace(" ", "%20", StringComparison.Ordinal);
        return new Uri($"https://huggingface.co/{escapedRepository}/resolve/{revision}/{escapedFile}");
    }

    private sealed record ResolvedDownload(
        string RepositoryFile,
        string OutputPath);
}
