using System.Text;
using System.Threading.RateLimiting;
using DotNetEnv;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using ShootsNLadders.Api;
using ShootsNLadders.Api.RateLimiting;
using ShootsNLadders.Core.Interfaces;
using ShootsNLadders.Core.Services;
using ShootsNLadders.Infrastructure.Data;
using ShootsNLadders.Infrastructure.Identity;
using ShootsNLadders.Infrastructure.Repositories;
using ShootsNLadders.Infrastructure.Security;

Env.TraversePath().NoClobber().Load();

var builder = WebApplication.CreateBuilder(args);

DevelopmentSecrets.EnsureNotUsedOutsideDevelopment(builder.Configuration, builder.Environment);

var connectionString = builder.Configuration.GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "ConnectionStrings:Default is not configured. Copy server/.env.example to server/.env and fill it in.");
}

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

builder.Services.AddOptions<EncryptionOptions>()
    .BindConfiguration(EncryptionOptions.SectionName)
    .ValidateDataAnnotations()
    .Validate(o => EncryptionOptions.IsValidKey(o.Key), "Encryption:Key must be 32 random bytes, base64-encoded.")
    .ValidateOnStart();
builder.Services.AddSingleton<FieldEncryptor>();

builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
// Must be the same AppDbContext instance, or saves silently do nothing.
builder.Services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());

builder.Services.AddScoped<IEntryRepository, EntryRepository>();
builder.Services.AddScoped<IEntryService, EntryService>();

builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddOptions<JwtOptions>()
    .BindConfiguration(JwtOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddSingleton<AccessTokenGenerator>();

builder.Services.AddIdentityCore<AppUser>(options =>
    {
        options.Password.RequiredLength = PasswordPolicyValidator.MinLength;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredUniqueChars = 1;
    })
    .AddRoles<IdentityRole<Guid>>()
    .AddPasswordValidator<PasswordPolicyValidator>()
    .AddEntityFrameworkStores<AppDbContext>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<AdminSeeder>();
builder.Services.AddScoped<IInviteService, InviteService>();
builder.Services.AddScoped<IUserProfileService, UserProfileService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
    {
        var jwt = jwtOptions.Value;
        bearer.MapInboundClaims = false;
        bearer.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ClockSkew = TimeSpan.Zero,
            NameClaimType = "name",
            RoleClaimType = "role",
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddOptions<RateLimitOptions>()
    .BindConfiguration(RateLimitOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = RateLimitPolicies.OnRejected;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(RateLimitPolicies.Fallback);
    options.AddPolicy(RateLimitGroups.Auth, context => RateLimitPolicies.PerIp(context, o => o.Auth));
    options.AddPolicy(RateLimitGroups.Session, context => RateLimitPolicies.PerIp(context, o => o.Session));
    options.AddPolicy(RateLimitGroups.Write, context => RateLimitPolicies.PerUser(context, o => o.Write));
    options.AddPolicy(RateLimitGroups.Read, context => RateLimitPolicies.PerUser(context, o => o.Read));
    options.AddPolicy(RateLimitGroups.Admin, context => RateLimitPolicies.PerUser(context, o => o.Admin));
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<AdminSeeder>().SeedAsync(skipPasswordRules: app.Environment.IsDevelopment());
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseStatusCodePages();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();
RateLimitPolicies.EnsureEveryEndpointHasGroup(app);

app.Run();
