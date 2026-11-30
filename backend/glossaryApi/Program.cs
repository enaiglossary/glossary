using Microsoft.EntityFrameworkCore;
using glossaryApi.Data;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using glossaryApi.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Models;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpClient();
builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Version = "v1",
        Title = "Glossary API",
        Description = "API for managing glossary terms, translations, and suggestions",
        Contact = new OpenApiContact
        {
            Name = "Glossary app",
        }
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Enter 'Bearer' [space] and then your token in the text input below.",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
});

// Settings come from appsettings.json, then appsettings.{Environment}.json, then environment
// variables (Azure App Service "App settings"); later sources override earlier ones.
var config = builder.Configuration;

string[] requiredSettings = { "JwtKey", "JwtIssuer", "JwtAudience", "SQLSERVERHOST", "SQLSERVERUSER", "SQLSERVERPASSWORD" };
var missingSettings = requiredSettings.Where(key => string.IsNullOrWhiteSpace(config[key])).ToList();
if (missingSettings.Count > 0)
{
    throw new InvalidOperationException(
        $"Missing required settings: {string.Join(", ", missingSettings)}. " +
        "Set them as environment variables (on Azure: App Service > Settings > Environment variables) " +
        "or, for local development, in appsettings.Development.json.");
}

var jwtKey = config["JwtKey"]!;
var jwtIssuer = config["JwtIssuer"]!;
var jwtAudience = config["JwtAudience"]!;

if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException("JwtKey must be at least 32 characters long.");
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var cookieValue = context.Request.Cookies["auth"];
                context.Token = cookieValue;
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

// The builder escapes special characters (e.g. ';' in the password) correctly.
var connStr = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder
{
    DataSource = $"{config["SQLSERVERHOST"]},{config.GetValue<int>("SQLSERVERPORT", 1433)}",
    InitialCatalog = config["SQLSERVER_DATABASE"] ?? "glossarydb",
    UserID = config["SQLSERVERUSER"],
    Password = config["SQLSERVERPASSWORD"],
    Encrypt = true,
    TrustServerCertificate = config.GetValue<bool>("SQLSERVER_TRUST_SERVER_CERTIFICATE", false),
}.ConnectionString;

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connStr)
);

builder.Services.AddScoped<LanguageService>();
builder.Services.AddSingleton<RateLimitingService>();
builder.Services.AddHostedService<RateLimitingCleanupService>();
builder.Services.AddScoped<NotificationSettingsService>();
builder.Services.AddScoped<EmailNotificationService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend",
        policy => policy.WithOrigins("http://localhost:3000", "http://localhost:3001")
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowCredentials());
});


// Azure App Service terminates HTTPS at its proxy; trust X-Forwarded-Proto so Request.IsHttps is correct.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

if (string.IsNullOrWhiteSpace(app.Configuration["CAPTCHA_SECRET_KEY"]))
{
    app.Logger.LogWarning("CAPTCHA_SECRET_KEY is not set; suggestion submissions will be rejected until it is configured.");
}

app.UseForwardedHeaders();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Glossary API v1");
    options.RoutePrefix = "swagger";
    options.DocumentTitle = "Glossary API Documentation";
});
app.UseHsts();
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.StatusCode = 500;
        context.Response.ContentType = "application/json";

        var exceptionHandlerPathFeature = context.Features.Get<IExceptionHandlerPathFeature>();
        var error = exceptionHandlerPathFeature?.Error;

        await context.Response.WriteAsJsonAsync(new
        {
            message = "An unexpected error occurred.",
            detail = error?.Message
        });
    });
});

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseRouting();
app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapFallback("/api/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html");
app.Run();
