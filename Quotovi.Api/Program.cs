using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Quotovi.Api.Auth;
using Quotovi.Api.Domain;
using Quotovi.Api.Persistence;
using Quotovi.Api.Persistence.InMemory;

var builder = WebApplication.CreateBuilder(args);

// Baca gresku ako kljuc nedostaje, da aplikacija nikad ne radi sa podrazumevanim kljucem.
var jwt = JwtOptions.FromConfiguration(builder.Configuration);

builder.Services.AddControllers(options =>
{
    // Kljucevi u validacionim greskama su camelCase, kao i sam JSON.
    options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider());
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;

    // API prima samo JSON. Bez ovoga bi citanje forme davalo 500 ili 400 umesto 415.
    options.ValueProviderFactories.RemoveType<FormValueProviderFactory>();
    options.ValueProviderFactories.RemoveType<FormFileValueProviderFactory>();
    options.ValueProviderFactories.RemoveType<JQueryFormValueProviderFactory>();
})
// Poruka o neispravnom JSON-u ne otkriva .NET tipove.
.AddJsonOptions(options => options.AllowInputFormatterExceptionMessages = false);
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .WithExposedHeaders("Location")));

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Bez ovoga handler preimenuje sub i role, pa provere uloge i korisnika tiho ne rade.
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = jwt.SigningKey,
            ValidateIssuerSigningKey = true,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            NameClaimType = JwtRegisteredClaimNames.Sub,
            RoleClaimType = JwtTokenService.RoleClaim,
            ClockSkew = TimeSpan.Zero
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddSingleton(jwt);
builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddSingleton<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();

// Granica prema bazi: kad baza bude spremna, menjaju se ove registracije, a kontroleri ne.
builder.Services.AddSingleton<IQuoteRepository, InMemoryQuoteRepository>();
builder.Services.AddSingleton<IUserRepository, InMemoryUserRepository>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler(new ExceptionHandlerOptions
    {
        // Greske klijenta koje prijavi server (na primer preveliko telo) ostaju 4xx, a ne 500.
        StatusCodeSelector = exception => exception is BadHttpRequestException badRequest
            ? badRequest.StatusCode
            : StatusCodes.Status500InternalServerError
    });
}

app.UseStatusCodePages();
app.UseHttpsRedirection();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapHealthChecks("/health").WithMetadata(new HttpMethodMetadata(["GET", "HEAD"]));

// Sve rute su zasticene, osim akcija koje eksplicitno imaju [AllowAnonymous].
app.MapControllers().RequireAuthorization();

if (app.Environment.IsDevelopment())
{
    await DevDataSeeder.SeedAsync(app);
}

await app.RunAsync();
