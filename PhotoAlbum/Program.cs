using Azure.Identity;
using Azure.Storage.Blobs;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration.AzureAppConfiguration;
using PhotoAlbum.Data;
using PhotoAlbum.Services;

var builder = WebApplication.CreateBuilder(args);

// Load non-secret application settings from Azure App Configuration (when
// configured) using Managed Identity. The endpoint is supplied via the
// AZURE_APP_CONFIGURATION_ENDPOINT environment variable injected by the
// deployment agent; it is intentionally never stored in appsettings.json.
// Registered after the default file-based providers so App Configuration
// values override local defaults during cutover, and skipped entirely for
// local development when the variable is not set.
var appConfigEndpoint = Environment.GetEnvironmentVariable("AZURE_APP_CONFIGURATION_ENDPOINT");
if (!string.IsNullOrWhiteSpace(appConfigEndpoint))
{
    builder.Configuration.AddAzureAppConfiguration(options =>
    {
        options.Connect(new Uri(appConfigEndpoint), new DefaultAzureCredential());
    });
    builder.Services.AddAzureAppConfiguration();
}

// Add services to the container.
builder.Services.AddRazorPages();

// Authentication/authorization: the gallery is public, but state-changing
// operations (photo delete) require an authenticated admin (CWE-306).
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Login";
        options.AccessDeniedPath = "/Login";
    });
builder.Services.AddAuthorization();

// Add DbContext. Connects to Azure SQL Database using Managed Identity
// (Authentication=Active Directory Default in the connection string, backed
// by Microsoft.Data.SqlClient's DefaultAzureCredential-based token
// acquisition). No username/password/local connection strings are used; the
// full connection string is supplied via the ConnectionStrings__DefaultConnection
// environment variable (provisioned by infra/main.bicep) and is never
// hardcoded in appsettings.json.
var sqlConnectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(sqlConnectionString))
{
    throw new InvalidOperationException(
        "Configuration value 'ConnectionStrings:DefaultConnection' (ConnectionStrings__DefaultConnection) is required.");
}
builder.Services.AddDbContext<PhotoAlbumContext>(options =>
    options.UseSqlServer(sqlConnectionString));

// Register Azure Blob Storage clients. Photo content is stored in the 'photos'
// container (provisioned by infra/main.bicep). Authentication uses Managed
// Identity via DefaultAzureCredential; the endpoint/container name are
// supplied via AzureStorageBlob__Endpoint / AzureStorageBlob__ContainerName
// (container app environment variables) or appsettings for local development.
var blobEndpoint = builder.Configuration["AzureStorageBlob:Endpoint"];
if (string.IsNullOrWhiteSpace(blobEndpoint))
{
    throw new InvalidOperationException(
        "Configuration value 'AzureStorageBlob:Endpoint' (AzureStorageBlob__Endpoint) is required.");
}
var blobContainerName = builder.Configuration["AzureStorageBlob:ContainerName"] ?? "photos";

// Azure SDK clients are thread-safe and designed to be reused: register as singletons.
builder.Services.AddSingleton(new BlobServiceClient(new Uri(blobEndpoint), new DefaultAzureCredential()));
builder.Services.AddSingleton(sp =>
    sp.GetRequiredService<BlobServiceClient>().GetBlobContainerClient(blobContainerName));

// Register PhotoService
builder.Services.AddScoped<IPhotoService, PhotoService>();

// Configure form options for file uploads
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 10485760; // 10MB
    options.ValueLengthLimit = 10485760;
    options.MultipartBoundaryLengthLimit = 128;
});

var app = builder.Build();

if (!string.IsNullOrWhiteSpace(appConfigEndpoint))
{
    app.UseAzureAppConfiguration();
}

// Run database migrations on startup in all environments (skip only when flagged as test)
var isTestEnvironment = app.Configuration.GetValue<bool>("IsTestEnvironment");
if (!isTestEnvironment)
{
    try
    {
        using var scope = app.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<PhotoAlbumContext>();
        await context.Database.MigrateAsync();
    }
    catch (Exception ex)
    {
        // Log and rethrow to fail fast if migrations cannot be applied
        Console.WriteLine($"Database migration failed: {ex}");
        throw;
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

// Enable static files with cache headers
app.UseStaticFiles(new Microsoft.AspNetCore.Builder.StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        // Cache static files for 1 hour
        ctx.Context.Response.Headers.Append("Cache-Control", "public,max-age=3600");
    }
});

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();

// Make the implicit Program class public for testing
public partial class Program { }
