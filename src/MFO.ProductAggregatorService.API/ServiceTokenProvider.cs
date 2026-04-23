using Microsoft.Extensions.Caching.Memory;
using System.IdentityModel.Tokens.Jwt;

namespace MFO.ProductAggregatorService.API;

public class ServiceTokenProvider
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IMemoryCache _cache;
    private readonly IConfiguration _configuration;
    private const string CacheKey = "ServiceAuthToken";

    public ServiceTokenProvider(IHttpClientFactory httpClientFactory, IMemoryCache cache, IConfiguration configuration)
    {
        _httpClientFactory = httpClientFactory;
        _cache = cache;
        _configuration = configuration;
    }

    public async Task<string> GetTokenAsync(CancellationToken cancellationToken = default)
    {
        if (_cache.TryGetValue<string>(CacheKey, out var cachedToken) && !string.IsNullOrEmpty(cachedToken))
            return cachedToken;

        var client = _httpClientFactory.CreateClient("AuthClient");

        var payload = new
        {
            Email = _configuration["ServiceAuth:Email"],
            Password = _configuration["ServiceAuth:Password"]
        };

        var resp = await client.PostAsJsonAsync("api/authentication/authenticate", payload, cancellationToken);
        resp.EnsureSuccessStatusCode();

        // UserService returns the token string (JSON string). Trim quotes if necessary.
        var raw = await resp.Content.ReadAsStringAsync(cancellationToken);
        var token = raw.Trim('"');

        // Parse expiry to cache until token expires (with small safety margin)
        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(token);
        var expiresUtc = jwt.ValidTo;
        var ttl = expiresUtc - DateTime.UtcNow;
        if (ttl <= TimeSpan.Zero) ttl = TimeSpan.FromMinutes(1); // fallback

        // Cache for ttl minus a small margin to force refresh slightly before expiry
        var cacheDuration = ttl > TimeSpan.FromSeconds(30) ? ttl - TimeSpan.FromSeconds(10) : ttl;
        _cache.Set(CacheKey, token, cacheDuration);

        return token;
    }
}
