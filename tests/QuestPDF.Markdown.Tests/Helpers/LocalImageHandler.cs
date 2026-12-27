using System.Net;

namespace QuestPDF.Markdown.Tests.Helpers;

/// <summary>
/// Serves images from the test Images directory instead of downloading them,
/// so tests do not depend on the network or on the output of an external service.
/// The file name is taken from the last segment of the requested URL.
/// </summary>
internal sealed class LocalImageHandler : HttpMessageHandler
{
    private static readonly string ImagesPath = Path.Combine(AppContext.BaseDirectory, "Images");

    internal static HttpClient Client { get; } = new(new LocalImageHandler());

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    )
    {
        var fileName = Path.GetFileName(request.RequestUri?.AbsolutePath ?? string.Empty);
        var path = Path.Combine(ImagesPath, fileName);

        if (string.IsNullOrEmpty(fileName) || !File.Exists(path))
            return new HttpResponseMessage(HttpStatusCode.NotFound);

        var bytes = await File.ReadAllBytesAsync(path, cancellationToken);
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes) };
    }
}
