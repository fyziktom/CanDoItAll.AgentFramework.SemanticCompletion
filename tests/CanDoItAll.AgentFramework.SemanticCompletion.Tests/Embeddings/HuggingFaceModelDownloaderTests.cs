using System.Net;
using CanDoItAll.AgentFramework.SemanticCompletion.Onnx;

namespace CanDoItAll.AgentFramework.SemanticCompletion.Tests.Embeddings;

public sealed class HuggingFaceModelDownloaderTests
{
    public static IEnumerable<object[]> UnsafeFilePaths()
    {
        yield return ["../outside.onnx"];
        yield return [Path.GetFullPath(Path.Combine(Path.GetTempPath(), "rooted-model.onnx"))];
    }

    [Theory]
    [MemberData(nameof(UnsafeFilePaths))]
    public async Task DownloadAsync_RejectsFilesOutsideCanonicalOutputRoot(
        string unsafeFile)
    {
        var outputRoot = CreateTemporaryDirectory();
        var handler = new SequencedDownloadHandler([1, 2, 3]);
        using var httpClient = new HttpClient(handler);
        var downloader = new HuggingFaceModelDownloader(httpClient);

        try
        {
            _ = await Assert.ThrowsAsync<ArgumentException>(
                async () => await downloader.DownloadAsync(
                    new HuggingFaceModelDownloadOptions
                    {
                        OutputDirectory = outputRoot,
                        Files = [unsafeFile],
                    },
                    token: null));

            Assert.Equal(0, handler.CallCount);
            Assert.Empty(Directory.EnumerateFileSystemEntries(outputRoot));
        }
        finally
        {
            Directory.Delete(outputRoot, recursive: true);
        }
    }

    [Fact]
    public async Task DownloadAsync_RemovesPartialTempAndRetriesCompleteAsset()
    {
        var outputRoot = CreateTemporaryDirectory();
        var completeBytes = new byte[] { 10, 20, 30, 40 };
        var handler = new SequencedDownloadHandler(completeBytes);
        using var httpClient = new HttpClient(handler);
        var downloader = new HuggingFaceModelDownloader(httpClient);
        var options = new HuggingFaceModelDownloadOptions
        {
            OutputDirectory = outputRoot,
            Files = ["onnx/model.onnx"],
        };
        var outputPath = Path.Combine(outputRoot, "onnx", "model.onnx");

        try
        {
            _ = await Assert.ThrowsAsync<IOException>(
                async () => await downloader.DownloadAsync(options, token: null));

            Assert.False(File.Exists(outputPath));
            Assert.Empty(Directory.EnumerateFiles(
                outputRoot,
                "*.tmp",
                SearchOption.AllDirectories));

            var downloaded = await downloader.DownloadAsync(options, token: null);

            Assert.Equal(2, handler.CallCount);
            Assert.Equal([Path.GetFullPath(outputPath)], downloaded);
            Assert.Equal(completeBytes, await File.ReadAllBytesAsync(outputPath));
            Assert.Empty(Directory.EnumerateFiles(
                outputRoot,
                "*.tmp",
                SearchOption.AllDirectories));
        }
        finally
        {
            Directory.Delete(outputRoot, recursive: true);
        }
    }

    private static string CreateTemporaryDirectory()
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            $"semantic-completion-downloader-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }

    private sealed class SequencedDownloadHandler(byte[] completeBytes)
        : HttpMessageHandler
    {
        private int _callCount;

        public int CallCount => Volatile.Read(ref _callCount);

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var call = Interlocked.Increment(ref _callCount);
            HttpContent content = call == 1
                ? new StreamContent(new ThrowAfterFirstReadStream([1, 2]))
                : new ByteArrayContent(completeBytes);

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = content,
                RequestMessage = request,
            });
        }
    }

    private sealed class ThrowAfterFirstReadStream(byte[] partialBytes)
        : Stream
    {
        private bool _hasRead;

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => partialBytes.Length;

        public override long Position
        {
            get => _hasRead ? partialBytes.Length : 0;
            set => throw new NotSupportedException();
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            if (_hasRead)
            {
                throw new IOException("Simulated interrupted model download.");
            }

            _hasRead = true;
            var length = Math.Min(count, partialBytes.Length);
            partialBytes.AsSpan(0, length).CopyTo(buffer.AsSpan(offset, length));
            return length;
        }

        public override ValueTask<int> ReadAsync(
            Memory<byte> buffer,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (_hasRead)
            {
                return ValueTask.FromException<int>(
                    new IOException("Simulated interrupted model download."));
            }

            _hasRead = true;
            var length = Math.Min(buffer.Length, partialBytes.Length);
            partialBytes.AsMemory(0, length).CopyTo(buffer);
            return ValueTask.FromResult(length);
        }

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin)
            => throw new NotSupportedException();

        public override void SetLength(long value)
            => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count)
            => throw new NotSupportedException();
    }
}
