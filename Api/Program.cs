using Models;
using Api;
using Data;
using Logic.DependencyInjection;
using Logic.Services;
using Logic.Serialization;
using Api.Endpoints;
using Api.Serialization;
using Api.Services;
using Microsoft.AspNetCore.Identity;
using Refit;
using Scalar.AspNetCore;
using Migrations;
using Models.Entities;
using Serilog;
using Serilog.Events;
using Serilog.Context;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.ResponseCompression;
using System.Text;

var builder = WebApplication.CreateSlimBuilder(args);
builder.Host.UseSerilog((_, configuration) =>
{
    configuration
        .MinimumLevel.Information()
        .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
        .Enrich.FromLogContext()
        .Enrich.WithClientIp()
        .Enrich.WithCorrelationId()
        .WriteTo.Console();
});

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, ApiJsonContext.Default);
});
builder.Services.AddValidation();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.AddMemoryCache();
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(
        ["application/wasm", "application/octet-stream"]);
});
builder.Services.AddSingleton<DiskContentCache>();
builder.Services.AddSqlQueryPipeline();
builder.Services.AddApplicationServices();
builder.Services.AddHostedService<ImageCleanupService>();
builder.Services.AddScoped<IDatabaseInitializer, DatabaseInitializer>();

builder.Services
    .AddIdentityCore<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = false;
        options.SignIn.RequireConfirmedEmail = false;
    })
    .AddRoles<ApplicationRole>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var key = builder.Configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("Jwt:Key is required.");
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "CarForum",
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "CarForum.UI",
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var principal = context.Principal;
                var userId = principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                var tokenSecurityStamp = principal?
                    .FindFirst(IJwtTokenService.SecurityStampClaimType)?.Value;
                if (userId is null || tokenSecurityStamp is null)
                {
                    context.Fail("The access token is no longer valid.");
                    return;
                }

                var userManager = context.HttpContext.RequestServices
                    .GetRequiredService<UserManager<ApplicationUser>>();
                var user = await userManager.FindByIdAsync(userId);
                if (user is null || user.IsDisabled
                    || !string.Equals(
                        user.SecurityStamp ?? "", tokenSecurityStamp, StringComparison.Ordinal))
                {
                    context.Fail("The account is disabled or the access token is no longer valid.");
                    return;
                }

                var viewAsAdminId = principal?
                    .FindFirstValue(IJwtTokenService.ViewAsAdminClaimType);
                if (viewAsAdminId is not null)
                {
                    var viewAsAdminSecurityStamp = principal?
                        .FindFirstValue(IJwtTokenService.ViewAsAdminSecurityStampClaimType);
                    if (!Guid.TryParse(viewAsAdminId, out var adminId)
                        || string.IsNullOrWhiteSpace(viewAsAdminSecurityStamp))
                    {
                        context.Fail("The view-as session is no longer valid.");
                        return;
                    }

                    var admin = await userManager.FindByIdAsync(adminId.ToString());
                    if (admin is null || admin.IsDisabled
                        || !await userManager.IsInRoleAsync(admin, RoleNames.Admin)
                        || !string.Equals(
                            admin.SecurityStamp,
                            viewAsAdminSecurityStamp,
                            StringComparison.Ordinal))
                    {
                        context.Fail("The original administrator session is no longer valid.");
                        return;
                    }
                }
            }
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(RoleNames.Admin, policy => policy.RequireRole(RoleNames.Admin));

builder.Services.AddHttpClient("Nhtsa", client =>
{
    client.BaseAddress = new Uri("https://vpic.nhtsa.dot.gov/api/vehicles/");
    client.Timeout = TimeSpan.FromSeconds(15);
}).AddTypedClient<INhtsaApi>((client, _) =>
    RestService.ForGenerated<INhtsaApi>(client, VehicleJsonContext.Default));

builder.Services.AddHttpClient("AutoDev", client =>
{
    client.BaseAddress = new Uri("https://api.auto.dev/");
    client.Timeout = TimeSpan.FromSeconds(20);
}).AddTypedClient<IAutoDevApi>((client, _) =>
    RestService.ForGenerated<IAutoDevApi>(client, VehiclePhotoJsonContext.Default));

builder.Services.AddHttpClient("CarImages", client =>
{
    client.BaseAddress = new Uri("https://carimagesapi.com/");
    client.Timeout = TimeSpan.FromSeconds(30);
    foreach (var configuredReferer in new[]
             {
                 builder.Configuration["COOLIFY_FQDN"],
                 builder.Configuration["COOLIFY_URL"],
                 "https://car-forum.hesamian.com"
             })
    {
        var referer = configuredReferer?.Split(',', StringSplitOptions.TrimEntries)[0];
        if (string.IsNullOrWhiteSpace(referer))
        {
            continue;
        }
        if (!referer.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !referer.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            referer = $"https://{referer}";
        }
        if (Uri.TryCreate(referer, UriKind.Absolute, out var refererUri) &&
            !string.IsNullOrWhiteSpace(refererUri.Host))
        {
            client.DefaultRequestHeaders.Referrer = refererUri;
            break;
        }
    }
}).AddTypedClient<ICarImagesApi>((client, _) =>
    RestService.ForGenerated<ICarImagesApi>(client, VehiclePhotoJsonContext.Default));

builder.Services.AddHttpClient("Gravatar", client =>
{
    client.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddHttpClient<IVehiclePhotoService, VehiclePhotoService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddCors(options =>
    options.AddPolicy("DevelopmentClient", policy =>
        policy.WithOrigins("http://localhost:5151", "https://localhost:7151")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()));

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var initializer = scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>();
    await initializer.InitializeAsync(CancellationToken.None);
    var globalConfig = scope.ServiceProvider.GetRequiredService<IGlobalConfigService>();
    await globalConfig.InitializeAsync(CancellationToken.None);
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSerilogRequestLogging(options =>
{
    options.GetLevel = (context, elapsed, exception) =>
    {
        var path = context.Request.Path.Value ?? "";
        if (path.StartsWith("/_framework/", StringComparison.OrdinalIgnoreCase) ||
            path.Equals("/favicon.ico", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/css/", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/js/", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/images/", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".css", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".js", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".wasm", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".dat", StringComparison.OrdinalIgnoreCase))
        {
            return LogEventLevel.Verbose;
        }

        if (exception is not null || context.Response.StatusCode >= StatusCodes.Status500InternalServerError)
        {
            return LogEventLevel.Error;
        }

        if (context.Response.StatusCode >= StatusCodes.Status400BadRequest || elapsed >= 1000)
        {
            return LogEventLevel.Warning;
        }

        return LogEventLevel.Information;
    };
});

if (app.Environment.IsDevelopment())
{
    app.UseCors("DevelopmentClient");
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.Title = "Car Forum API";
        options.Theme = ScalarTheme.DeepSpace;
    });
}

app.UseAuthentication();
app.UseAuthorization();
app.Use(async (context, next) =>
{
    var principal = context.User;
    using (LogContext.PushProperty(
        "UserId", principal.FindFirstValue(ClaimTypes.NameIdentifier)))
    using (LogContext.PushProperty(
        "UserName", principal.FindFirstValue(ClaimTypes.Name)))
    using (LogContext.PushProperty(
        "UserEmail", principal.FindFirstValue(ClaimTypes.Email)))
    using (LogContext.PushProperty(
        "UserRoles", principal.FindAll(ClaimTypes.Role).Select(role => role.Value).ToArray()))
    {
        await next(context);
    }
});
app.UseDefaultFiles();
var contentTypes = new FileExtensionContentTypeProvider
{
    Mappings =
    {
        [".dat"] = "application/octet-stream"
    }
};
var staticFileOptions = new StaticFileOptions
{
    ContentTypeProvider = contentTypes,
    OnPrepareResponse = context =>
    {
        if (context.File.Name.EndsWith(".html", StringComparison.OrdinalIgnoreCase) ||
            context.File.Name.Equals("app.css", StringComparison.OrdinalIgnoreCase))
        {
            context.Context.Response.Headers.CacheControl = "no-cache";
            return;
        }

        var path = context.Context.Request.Path.Value ?? "";
        if ((path.StartsWith("/_framework/", StringComparison.Ordinal) &&
             !path.EndsWith("/blazor.webassembly.js", StringComparison.Ordinal)) ||
            path.StartsWith("/css/app.", StringComparison.Ordinal) ||
            path.StartsWith("/js/color-mode.", StringComparison.Ordinal) ||
            path.StartsWith("/js/site-theme.", StringComparison.Ordinal))
        {
            context.Context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        }
    }
};
app.UseResponseCompression();
app.UseStaticFiles(staticFileOptions);

app.MapApplicationEndpoints();
app.MapHealthChecks("/health").AllowAnonymous();
app.UseSpa(spa =>
{
    spa.Options.SourcePath = "wwwroot";
    spa.Options.DefaultPageStaticFileOptions = staticFileOptions;
});

app.Run();
