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
        const string prefix = "Basic ";
        int count = checked(Encoding.ASCII.GetByteCount(apiKey) + 1 + Encoding.ASCII.GetByteCount(apiSecret));
        int length = checked(prefix.Length + (count + 2) / 3 * 4);
        string header = string.Create(length, (apiKey, apiSecret, count), static (destination, state) =>
        {
            prefix.AsSpan().CopyTo(destination);
            Span<byte> bytes = state.count <= 256 ? stackalloc byte[state.count] : new byte[state.count];
            try
            {
                int offset = Encoding.ASCII.GetBytes(state.apiKey, bytes);
                bytes[offset++] = (byte)':';
                Encoding.ASCII.GetBytes(state.apiSecret, bytes[offset..]);
                Convert.TryToBase64Chars(bytes, destination[prefix.Length..], out _);
            }
            finally
            {
                System.Security.Cryptography.CryptographicOperations.ZeroMemory(bytes);
            }
        });
        return ("Authorization", header);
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
