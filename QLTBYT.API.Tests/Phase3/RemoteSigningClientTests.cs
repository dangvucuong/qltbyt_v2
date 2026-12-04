using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using QLTBYT.API.Configuration;
using QLTBYT.API.Services;

namespace QLTBYT.API.Tests.Phase3;

public class RemoteSigningClientTests
{
    [Fact]
    public async Task Accepts_Pending_And_Uses_Only_Matching_Document()
    {
        using var http = new HttpClient(new FakeCa2());
        var client = new RemoteSigningClient(http, Options.Create(new RemoteSigningSettings
        {
            Enabled = true, AllowedUsername = "qa", BaseUrl = "https://ca2.example.test",
            UserId = "test", SpId = "service", SpPassword = "fake",
            SerialNumber = "AB-12", TsaUrl = "https://tsa.example.test"
        }));

        Assert.True(client.CanSign("qa"));
        Assert.False(client.CanSign("other"));
        Assert.Equal(new byte[] { 1 }, Assert.Single(await client.GetCertificatesAsync(default)));
        Assert.Equal("pending", (await client.StartAsync("TX1", "DOC1", new byte[] { 3 }, default)).State);
        var result = await client.StatusAsync("TX1", "DOC1", default);
        Assert.Equal("signed", result.State);
        Assert.Equal(new byte[] { 2 }, result.Signature);
    }

    private sealed class FakeCa2 : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Assert.True(request.Content!.Headers.ContentLength > 0);
            using var payload = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
            var body = payload.RootElement;
            Assert.Equal("test", body.GetProperty("user_id").GetString());
            var json = request.RequestUri!.AbsolutePath switch
            {
                "/rssp/v2/neac/get_certificate" => """
                    {"status_code":200,"data":{"user_certificates":[{"serial_number":"ab12","cert_data":"AQ=="}]}}
                    """,
                "/api/data/sign" => Accept(body),
                "/api/data/status" => """
                    {"status_code":200,"data":{"transaction_id":"TX1","signatures":[
                      {"doc_id":"OTHER","signature_value":"AQ=="},
                      {"doc_id":"DOC1","signature_value":"Ag=="}
                    ]}}
                    """,
                _ => throw new InvalidOperationException("Unexpected request path")
            };
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        }

        private static string Accept(JsonElement body)
        {
            Assert.Equal("TX1", body.GetProperty("transaction_id").GetString());
            Assert.Equal("AB12", body.GetProperty("serial_number").GetString());
            var file = body.GetProperty("sign_files")[0];
            Assert.Equal("DOC1", file.GetProperty("doc_id").GetString());
            Assert.Equal("Aw==", file.GetProperty("data_to_be_signed").GetString());
            return """{"status_code":200,"data":{"transaction_id":"TX1","sign_files":null}}""";
        }
    }
}
