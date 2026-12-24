using System.IO;
using System.Net;
using System.Net.Http;
using ExamPilotAI.Services.Documents;
using Xunit;

namespace ExamPilotAI.Tests;

public sealed class PublicUrlImporterTests
{
    [Fact]
    public async Task WikipediaUsesReviewedQueryAndBuildsLinksFromPageIds()
    {
        using var client = new HttpClient(new StubHandler(uri =>
        {
            Assert.Equal("en.wikipedia.org", uri.Host);
            Assert.EndsWith("srsearch=A%26B", uri.AbsoluteUri);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"query":{"search":[{"pageid":42,"title":"Example","snippet":"<b>Study</b> excerpt","url":"file:///bad"}]}}""")
            };
        }));
        var page = Assert.Single(await ExamPilotAI.Services.AI.Wikipedia.SearchAsync("A&B", TestContext.Current.CancellationToken, client));
        Assert.Equal("Study excerpt", page.Text);
        Assert.EndsWith("https://en.wikipedia.org/?curid=42", page.Name);
    }

    [Fact]
    public async Task LocalAddressesAndRedirectsAreRejectedBeforeSendingAnotherRequest()
    {
        var handler = new StubHandler(_ =>
        {
            var redirect = new HttpResponseMessage(HttpStatusCode.Found);
            redirect.Headers.Location = new Uri("http://127.0.0.1/private");
            return redirect;
        });
        using var client = new HttpClient(handler);
        await Assert.ThrowsAsync<InvalidDataException>(() => PublicUrlImporter.ImportAsync("http://[::1]/", client));
        await Assert.ThrowsAsync<InvalidDataException>(() => PublicUrlImporter.ImportAsync("http://user:pass@example.com/", client));
        Assert.Equal(0, handler.Requests);
        await Assert.ThrowsAsync<InvalidDataException>(() => PublicUrlImporter.ImportAsync("http://example.com/", client));
        Assert.Equal(1, handler.Requests);
        Assert.False(PublicUrlImporter.IsPublicAddress(IPAddress.Parse("::ffff:192.168.1.1")));
        Assert.False(PublicUrlImporter.IsPublicAddress(IPAddress.Parse("100.64.0.1")));
        Assert.False(PublicUrlImporter.IsPublicAddress(IPAddress.Parse("fe80::1")));
        Assert.True(PublicUrlImporter.IsPublicAddress(IPAddress.Parse("93.184.216.34")));
    }

    [Fact]
    public async Task ExtractsHtmlAsTextAndPreservesFinalSource()
    {
        var handler = new StubHandler(uri =>
        {
            if (uri.AbsolutePath == "/start")
            {
                var redirect = new HttpResponseMessage(HttpStatusCode.MovedPermanently);
                redirect.Headers.Location = new Uri("/lesson", UriKind.Relative);
                return redirect;
            }
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("<html><head><title>Study</title></head><body><p>Ratio &amp; percentage.</p><script>ignore-me</script></body></html>",
                    System.Text.Encoding.UTF8, "text/html")
            };
        });
        using var client = new HttpClient(handler);
        var material = await PublicUrlImporter.ImportAsync("https://example.com/start#preview", client);
        Assert.Equal(2, handler.Requests);
        Assert.Equal("https://example.com/lesson", material.SourceUrl);
        Assert.Equal("Study", material.Name);
        Assert.Equal("Ratio & percentage.", Assert.Single(material.Pages).Text);
    }

    [Fact]
    public async Task HandlesAccessDeniedAndOversizedResponses()
    {
        using var denied = new HttpClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.Forbidden)));
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => PublicUrlImporter.ImportAsync("https://example.com/", denied));
        Assert.Contains("403", error.Message);
        using var large = new HttpClient(new StubHandler(_ =>
        {
            var content = new ByteArrayContent(new byte[DocumentImporter.MaxTextBytes + 1]);
            content.Headers.ContentType = new("text/plain");
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
        }));
        await Assert.ThrowsAsync<InvalidDataException>(() => PublicUrlImporter.ImportAsync("https://example.com/", large));
    }

    [Fact]
    public async Task RejectsHtmlThatExceedsTheParserNestingLimit()
    {
        var nested = string.Concat(Enumerable.Repeat("<div>", 150))
            + "Study text" + string.Concat(Enumerable.Repeat("</div>", 150));
        using var client = new HttpClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(nested, System.Text.Encoding.UTF8, "text/html")
        }));
        await Assert.ThrowsAsync<InvalidDataException>(() => PublicUrlImporter.ImportAsync("https://example.com/", client));
    }

    private sealed class StubHandler(Func<Uri, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public int Requests { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            return Task.FromResult(respond(request.RequestUri!));
        }
    }
}
