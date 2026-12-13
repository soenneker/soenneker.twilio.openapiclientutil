using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Kiota.Http.HttpClientLibrary;
using Soenneker.Extensions.Configuration;
using Soenneker.Twilio.HttpClients.Abstract;
using Soenneker.Twilio.OpenApiClientUtil.Abstract;
using Soenneker.Twilio.OpenApiClient;
using Soenneker.Kiota.GenericAuthenticationProvider;
using Soenneker.Utils.AsyncSingleton;

namespace Soenneker.Twilio.OpenApiClientUtil;

/// <inheritdoc cref="ITwilioOpenApiClientUtil" />
public sealed class TwilioOpenApiClientUtil : ITwilioOpenApiClientUtil
{
    private readonly AsyncSingleton<TwilioOpenApiClient> _client;

    public TwilioOpenApiClientUtil(ITwilioOpenApiHttpClient httpClientUtil, IConfiguration configuration)
    {
        _client = new AsyncSingleton<TwilioOpenApiClient>((httpClientUtil, configuration), static async (state, token) =>
        {
            var (clientProvider, config) = ((ITwilioOpenApiHttpClient, IConfiguration))state;
            HttpClient httpClient = await clientProvider.Get(token).ConfigureAwait(false);

            (string authHeaderName, string authHeaderValue) = GetAuthenticationHeader(config);

            var requestAdapter = new HttpClientRequestAdapter(new GenericAuthenticationProvider(headerName: authHeaderName, headerValue: authHeaderValue), httpClient: httpClient);

            return new TwilioOpenApiClient(requestAdapter);
        });
    }

    private static (string headerName, string headerValue) GetAuthenticationHeader(IConfiguration configuration)
    {
        var apiKey = configuration.GetStringStrict("Twilio:ApiKey");
        var apiSecret = configuration.GetStringStrict("Twilio:ApiSecret");
        string credentials = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{apiKey}:{apiSecret}"));

        return ("Authorization", $"Basic {credentials}");
    }

    public ValueTask<TwilioOpenApiClient> Get(CancellationToken cancellationToken = default)
    {
        return _client.Get(cancellationToken);
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    public ValueTask DisposeAsync()
    {
        return _client.DisposeAsync();
    }
}
