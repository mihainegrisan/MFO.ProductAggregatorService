using System.Net.Http.Headers;

namespace MFO.ProductAggregatorService.API.HttpHandlers;

public class TokenPropagationHandler : DelegatingHandler
{
    private readonly ServiceTokenProvider _tokenProvider;

    public TokenPropagationHandler(ServiceTokenProvider tokenProvider)
    {
        _tokenProvider = tokenProvider;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await _tokenProvider.GetTokenAsync(cancellationToken);
        if (!string.IsNullOrEmpty(token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await base.SendAsync(request, cancellationToken);
    }
}
