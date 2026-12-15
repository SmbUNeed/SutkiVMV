using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Resend;
using SutkiVMVCS.Data;
using SutkiVMVCS.Data.Models;
using SutkiVMVCS.Services.Jobs;
using SutkiVMVCS.Services.Messaging;
using SutkiVMVCS.Services.Security;
using SutkiVMVCS.Services.Shared;
using SutkiVMVCS.Services.YooKassa;

var builder = WebApplication.CreateBuilder(args);

// ═══════════════════════════════════════════════════════════════════════
//  DATABASE
// ═══════════════════════════════════════════════════════════════════════

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// ═══════════════════════════════════════════════════════════════════════
//  FILE UPLOADS
// ═══════════════════════════════════════════════════════════════════════

var apartmentsUploadRelPath = builder.Configuration["Storage:ApartmentsUploadPath"]
    ?? "../../../../data/uploads";
var apartmentsUploadAbsPath = Path.GetFullPath(
    Path.Combine(builder.Environment.ContentRootPath, apartmentsUploadRelPath));
Directory.CreateDirectory(apartmentsUploadAbsPath);

var wikiUploadRelPath = builder.Configuration["Storage:WikiUploadPath"]
    ?? "../../../../data/wiki_places";
var wikiUploadAbsPath = Path.GetFullPath(
    Path.Combine(builder.Environment.ContentRootPath, wikiUploadRelPath));

var appUploadRelPath = builder.Configuration["Storage:AppUploadPath"]
    ?? "../../../../data/apk-releases";
var appUploadAbsPath = Path.GetFullPath(
    Path.Combine(builder.Environment.ContentRootPath, appUploadRelPath));
Directory.CreateDirectory(wikiUploadAbsPath);

builder.Services.AddSingleton(new UploadSettings(apartmentsUploadAbsPath, wikiUploadAbsPath, appUploadAbsPath));

// ═══════════════════════════════════════════════════════════════════════
//  SECURITY
// ═══════════════════════════════════════════════════════════════════════

var certPath = Environment.GetEnvironmentVariable("DP_CERT_PATH")!;
var certPassword = Environment.GetEnvironmentVariable("DP_CERT_PASSWORD")!;
var cert = X509CertificateLoader.LoadPkcs12FromFile(certPath, certPassword);

builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo("/etc/sutkivmv/keys"))
    .ProtectKeysWithCertificate(cert);

builder.Services.AddSingleton<FieldEncryptor>();

// ═══════════════════════════════════════════════════════════════════════
//  AUTHENTICATION & AUTHORISATION
// ═══════════════════════════════════════════════════════════════════════

var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Jwt:Key не настроен");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateIssuer = false,
            ValidateAudience = false,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

// ═══════════════════════════════════════════════════════════════════════
//  MVC & API
// ═══════════════════════════════════════════════════════════════════════

builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.ReferenceHandler =
            System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
        o.JsonSerializerOptions.PropertyNamingPolicy =
            System.Text.Json.JsonNamingPolicy.CamelCase;
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "SutkiVMV API",
        Version = "v1"
    });
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Введите JWT-токен: Bearer {token}"
    });
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id   = "Bearer"
                }
            },
            []
        }
    });
});

// ═══════════════════════════════════════════════════════════════════════
//  APP SERVICES
// ═══════════════════════════════════════════════════════════════════════

builder.Services.Configure<ResendClientOptions>(options =>
    options.ApiToken = builder.Configuration["Resend:ApiKey"]!);

builder.Services.AddHttpClient<IResend, ResendClient>();
builder.Services.AddHttpClient<IYooKassaService, YooKassaService>();

builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<SettingsService>();

builder.Services.AddSingleton<FcmService>();
builder.Services.AddMemoryCache();

builder.Services.AddSingleton<MaxBotWorker>();
builder.Services.AddSingleton<IMaxService>(sp => sp.GetRequiredService<MaxBotWorker>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<MaxBotWorker>());

builder.Services.AddHostedService<ICalSyncService>();
builder.Services.AddHostedService<CleanupStaleBookingsService>();

builder.Services.AddScoped<PasswordHasher>();
builder.Services.AddScoped<JwtTokenService>();

builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<BookingService>();
builder.Services.AddScoped<ApartmentService>();
builder.Services.AddScoped<AdminService>();
builder.Services.AddScoped<AmenityService>();
builder.Services.AddScoped<ClientService>();
builder.Services.AddScoped<DeviceTokenService>();
builder.Services.AddScoped<ICalService>();
builder.Services.AddScoped<PaymentService>();
builder.Services.AddScoped<PhotoService>();
builder.Services.AddScoped<WikiPlaceService>();
builder.Services.AddScoped<ReviewService>();

builder.Services.AddScoped<NotificationDispatchService>();

// ═══════════════════════════════════════════════════════════════════════
//  HELPERS
// ═══════════════════════════════════════════════════════════════════════


var hmacSecretKey = Convert.FromBase64String(builder.Configuration["Security:HmacSecretKey"] ?? "");
builder.Services.AddSingleton(ts => new TrigramService(hmacSecretKey));

// ═══════════════════════════════════════════════════════════════════════
//  CORS
// ═══════════════════════════════════════════════════════════════════════

var allowedOrigins = (builder.Configuration["AllowedOrigin"] ?? "http://localhost")
    .Split(',', StringSplitOptions.RemoveEmptyEntries);

builder.Services.AddCors(options =>
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(allowedOrigins)
              .AllowAnyMethod()
              .AllowAnyHeader()));

// ═══════════════════════════════════════════════════════════════════════
//  HOST OPTIONS — не останавливать хост если BackgroundService упал
// ═══════════════════════════════════════════════════════════════════════

builder.Services.Configure<HostOptions>(options =>
    options.BackgroundServiceExceptionBehavior = BackgroundServiceExceptionBehavior.Ignore);

// ═══════════════════════════════════════════════════════════════════════
//  PIPELINE
// ═══════════════════════════════════════════════════════════════════════

var app = builder.Build();

app.UseStaticFiles();
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(apartmentsUploadAbsPath),
    RequestPath = "/uploads",
    ContentTypeProvider = new FileExtensionContentTypeProvider()
});
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(wikiUploadAbsPath),
    RequestPath = "/wiki_places",
    ContentTypeProvider = new FileExtensionContentTypeProvider()
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// ── Settings API ─────────────────────────────────────────────────────
app.MapGet("/api/settings", async (SettingsService s) => await s.GetAsync());

app.MapPut("/api/admin/settings", async (SiteSettings dto, SettingsService s) =>
{
    await s.UpdateAsync(dto);
    return Results.Ok();
}).RequireAuthorization(policy => policy.RequireRole("Admin"));

app.Run();

// ═══════════════════════════════════════════════════════════════════════
//  RECORDS
// ═══════════════════════════════════════════════════════════════════════

public record UploadSettings(string ApartmentsUploadPath, string WikiUploadPath, string AppUploadPath);
