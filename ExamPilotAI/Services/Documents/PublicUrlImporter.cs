using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using ExamPilotAI.Models;
using HtmlAgilityPack;

namespace ExamPilotAI.Services.Documents;

public sealed class PublicUrlImporter
{
    private static readonly IPNetwork[] ReservedV4 = [
        IPNetwork.Parse("0.0.0.0/8"), IPNetwork.Parse("10.0.0.0/8"), IPNetwork.Parse("100.64.0.0/10"),
        IPNetwork.Parse("127.0.0.0/8"), IPNetwork.Parse("169.254.0.0/16"), IPNetwork.Parse("172.16.0.0/12"),
        IPNetwork.Parse("192.0.0.0/24"), IPNetwork.Parse("192.0.2.0/24"), IPNetwork.Parse("192.88.99.0/24"),
        IPNetwork.Parse("192.168.0.0/16"), IPNetwork.Parse("198.18.0.0/15"), IPNetwork.Parse("198.51.100.0/24"),
        IPNetwork.Parse("203.0.113.0/24"), IPNetwork.Parse("224.0.0.0/3")
    ];
    private static readonly IPNetwork GlobalV6 = IPNetwork.Parse("2000::/3");
    private static readonly IPNetwork[] ReservedV6 = [
        IPNetwork.Parse("2001::/23"), IPNetwork.Parse("2001:db8::/32"),
        IPNetwork.Parse("2002::/16"), IPNetwork.Parse("3fff::/20")
    ];
    internal static readonly HttpClient Client = new(new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        UseProxy = false,
        UseCookies = false,
        AutomaticDecompression = DecompressionMethods.All,
        ConnectCallback = ConnectToPublicAddressAsync,
        MaxResponseHeadersLength = 32
    });

    public Task<ImportedMaterial> ImportAsync(string address) => ImportAsync(address, Client);

    internal static async Task<ImportedMaterial> ImportAsync(string address, HttpClient client)
    {
        if (!Uri.TryCreate(address.Trim(), UriKind.Absolute, out var uri))
            throw new InvalidDataException("Enter an absolute public HTTP or HTTPS URL.");

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        for (var redirects = 0; redirects <= 5; redirects++)
        {
            uri = ValidateUri(uri);
            using var request = new HttpRequestMessage(HttpMethod.Get, uri)
            {
                Version = HttpVersion.Version11,
                VersionPolicy = HttpVersionPolicy.RequestVersionExact
            };
            request.Headers.UserAgent.ParseAdd("ExamPilotAI/1.0");
            using var response = await client.SendAsync(request,
                HttpCompletionOption.ResponseHeadersRead, timeout.Token).ConfigureAwait(false);
            if ((int)response.StatusCode is 301 or 302 or 303 or 307 or 308)
            {
                if (redirects == 5 || response.Headers.Location is not Uri location ||
                    !Uri.TryCreate(uri, location, out var next) ||
                    (uri.Scheme == Uri.UriSchemeHttps && next.Scheme != Uri.UriSchemeHttps))
                    throw new InvalidDataException("The site returned too many redirects or an invalid redirect.");
                uri = next;
                continue;
            }

            if (!response.IsSuccessStatusCode)
                throw new InvalidDataException($"The site returned HTTP {(int)response.StatusCode}. Check the address and access requirements.");

            var type = response.Content.Headers.ContentType;
            var mediaType = type?.MediaType?.ToLowerInvariant();
            if (mediaType is not ("text/html" or "application/xhtml+xml" or "text/plain" or "application/pdf"))
                throw new InvalidDataException("The URL must point to a public HTML page, plain text or PDF.");

            var limit = mediaType == "application/pdf" ? DocumentImporter.MaxPdfBytes : DocumentImporter.MaxTextBytes;
            if (response.Content.Headers.ContentLength > limit)
                throw new InvalidDataException($"The URL response exceeds the {limit / (1024 * 1024)} MB limit.");
            await using var stream = await response.Content.ReadAsStreamAsync(timeout.Token).ConfigureAwait(false);
            var bytes = await DocumentImporter.ReadLimitedAsync(stream, limit, timeout.Token).ConfigureAwait(false);
            var filename = Uri.UnescapeDataString(uri.Segments.LastOrDefault()?.Trim('/') ?? "");
            if (mediaType == "application/pdf")
                return DocumentImporter.FromPdf(filename.Length == 0 ? "Web document.pdf" : filename, bytes)
                    with { SourceUrl = uri.AbsoluteUri };

            var encoding = type?.CharSet is { Length: > 0 } charset ? Encoding.GetEncoding(charset.Trim('"')) : null;
            var text = DocumentImporter.Decode(bytes, encoding);
            if (mediaType == "text/plain")
                return DocumentImporter.FromText(filename.Length == 0 ? uri.IdnHost : filename, "Web text", uri.AbsoluteUri, bytes, text);

            return ExtractHtml(uri, bytes, text);
        }

        throw new InvalidDataException("The site returned too many redirects.");
    }

    private static ImportedMaterial ExtractHtml(Uri uri, byte[] bytes, string text)
    {
        var document = new HtmlDocument { OptionMaxNestedChildNodes = 128 };
        try
        {
            document.LoadHtml(text);
        }
        catch (Exception ex) when (ex is not (OutOfMemoryException or OperationCanceledException))
        {
            throw new InvalidDataException("The HTML page could not be parsed. Try a simpler page or paste the study text.", ex);
        }

        var title = HtmlEntity.DeEntitize(document.DocumentNode.SelectSingleNode("//title")?.InnerText ?? uri.IdnHost).Trim();
        foreach (var node in document.DocumentNode.SelectNodes("//script|//style|//noscript|//template|//iframe|//svg|//head")?.ToArray() ?? [])
            node.Remove();
        var body = document.DocumentNode.SelectSingleNode("//main|//article|//body") ?? document.DocumentNode;
        var builder = new StringBuilder();
        foreach (var node in body.Descendants())
        {
            if (node.NodeType == HtmlNodeType.Text)
                builder.Append(HtmlEntity.DeEntitize(node.InnerText));
            else if (node.Name is "p" or "div" or "li" or "br" or "section" or "h1" or "h2" or "h3" or "tr")
                builder.AppendLine();
        }
        return DocumentImporter.FromText(title.Length > 180 ? title[..180] : title, "Web page", uri.AbsoluteUri, bytes, builder.ToString());
    }

    internal static Uri ValidateUri(Uri uri)
    {
        if (uri.Scheme is not ("http" or "https") || uri.UserInfo.Length != 0 || uri.IsLoopback ||
            uri.HostNameType is UriHostNameType.Unknown or UriHostNameType.Basic)
            throw new InvalidDataException("Use a public HTTP or HTTPS URL without credentials.");

        var host = uri.IdnHost.TrimEnd('.');
        if (IPAddress.TryParse(host, out var address) ? !IsPublicAddress(address)
            : !host.Contains('.') || host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase) ||
              host.EndsWith(".local", StringComparison.OrdinalIgnoreCase) || host.EndsWith(".internal", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Local or private network addresses cannot be imported.");

        return new UriBuilder(uri) { Fragment = "" }.Uri;
    }

    internal static bool IsPublicAddress(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();
        return address.AddressFamily == AddressFamily.InterNetwork
            ? !ReservedV4.Any(network => network.Contains(address))
            : address.ScopeId == 0 && GlobalV6.Contains(address) && !ReservedV6.Any(network => network.Contains(address));
    }

    private static async ValueTask<Stream> ConnectToPublicAddressAsync(
        SocketsHttpConnectionContext context, CancellationToken cancellationToken)
    {
        var endpoint = context.DnsEndPoint;
        var addresses = IPAddress.TryParse(endpoint.Host, out var literal)
            ? [literal]
            : await Dns.GetHostAddressesAsync(endpoint.Host.TrimEnd('.') + ".", cancellationToken).ConfigureAwait(false);
        var local = NetworkInterface.GetAllNetworkInterfaces().SelectMany(adapter => adapter.GetIPProperties().UnicastAddresses)
            .Select(info => info.Address).ToHashSet();
        if (addresses.Length == 0 || addresses.Any(address => !IsPublicAddress(address) || local.Contains(address)))
            throw new HttpRequestException("The site resolves to a local or non-public address.");

        // Connect to the validated addresses without another DNS lookup.
        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
        try
        {
            await socket.ConnectAsync(addresses, endpoint.Port, cancellationToken).ConfigureAwait(false);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }
}
