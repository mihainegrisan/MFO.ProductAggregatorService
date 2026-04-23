using MFO.ProductAggregatorService.API;
using MFO.ProductAggregatorService.API.HttpHandlers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();



builder.Services.AddMemoryCache();

// Register IHttpContextAccessor (useful later for token propagation)
builder.Services.AddHttpContextAccessor();

// token provider & handler
builder.Services.AddSingleton<ServiceTokenProvider>();
builder.Services.AddTransient<TokenPropagationHandler>();

// HttpClient used to reach the auth endpoint (no handler attached)
builder.Services.AddHttpClient("UserService", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["UserService:BaseUrl"]);
});

// Example downstream client that will automatically attach the service token
builder.Services.AddHttpClient("CatalogService", client =>
    {
        client.BaseAddress = new Uri(builder.Configuration["CatalogService:BaseUrl"]);
    })
    .AddHttpMessageHandler<TokenPropagationHandler>();
builder.Services.AddHttpClient("PartnerManagementService", client =>
    {
        client.BaseAddress = new Uri(builder.Configuration["PartnerManagementService:BaseUrl"]);
    })
    .AddHttpMessageHandler<TokenPropagationHandler>();

// Local JWT validation (validate tokens issued by UserService)
// Expects configuration keys under "AuthenticationOptions": Issuer, Audience, SecretForKey (base64)
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidIssuer = builder.Configuration["AuthenticationOptions:Issuer"],
            ValidAudience = builder.Configuration["AuthenticationOptions:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Convert.FromBase64String(builder.Configuration["AuthenticationOptions:SecretForKey"]))
        };
    });

// Optional: add authorization policies if needed
builder.Services.AddAuthorization();



var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();




// Authentication & Authorization middlewares (local validation)
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers()
    .RequireAuthorization(); // require authenticated requests for all controllers

await app.RunAsync();

