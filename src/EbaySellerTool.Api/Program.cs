using System.Text.Json.Serialization;
using EbaySellerTool.Api.Batches;
using EbaySellerTool.Api.Data;
using EbaySellerTool.Api.Listings;
using EbaySellerTool.Api.Pricing;
using EbaySellerTool.Api.Runs;
using EbaySellerTool.Api.Scans;
using EbaySellerTool.Api.Settings;
using EbaySellerTool.Api.Status;
using EbaySellerTool.Api.Workspace;
using EbaySellerTool.Core.DependencyInjection;
using EbaySellerTool.Storage;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddUserSecrets<Program>(optional: true);
builder.Configuration.AddUserSettings();

// Settings saved in the app come last, so they win over appsettings, user-secrets and the CLI's setup file.
// The schema is owned by the EbaySellerTool.Migrations project; run it before starting the API.
builder.AddDatabaseSettings();

builder.Services.AddEbaySellerToolCore(builder.Configuration);
builder.Services.AddLocalStorage();
builder.Services.AddDbContext<SellerToolDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString(DatabaseSettingsExtensions.ConnectionStringName)));

builder.Services.Configure<WorkspaceOptions>(builder.Configuration.GetSection(WorkspaceOptions.SectionName));
builder.Services.AddSingleton<WorkspaceFiles>();
builder.Services.AddSingleton<BatchEvaluator>();
builder.Services.AddSingleton<BatchMapper>();
builder.Services.AddScoped<BatchService>();
builder.Services.AddSingleton<SignInStatusReader>();
builder.Services.AddSingleton<LiveListingReadiness>();
builder.Services.AddSingleton<RunQueue>();
builder.Services.AddSingleton<RunProgressStore>();
builder.Services.AddScoped<RunService>();
builder.Services.AddScoped<RunExecutor>();
builder.Services.AddHostedService<RunWorker>();
builder.Services.AddScoped<ListingQuery>();
builder.Services.AddScoped<AppSettingsStore>();
builder.Services.AddScoped<SettingsQuery>();
builder.Services.AddSingleton<PendingSignIn>();
builder.Services.AddSingleton<EbayAccountChoices>();
builder.Services.AddScoped<PriceSuggestionService>();

builder.Services.Configure<FormOptions>(options => options.MultipartBodyLengthLimit = ScanEndpoints.MaxUploadBytes);
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    // A malformed request body is the caller's mistake: answer 400, not 500.
    StatusCodeSelector = exception => exception is BadHttpRequestException badRequest
        ? badRequest.StatusCode
        : StatusCodes.Status500InternalServerError
});
app.UseStatusCodePages();

var api = app.MapGroup("/api");
api.MapStatusEndpoints();
api.MapBatchEndpoints();
api.MapBatchImageEndpoints();
api.MapScanEndpoints();
api.MapRunEndpoints();
api.MapListingEndpoints();
api.MapSettingsEndpoints();
api.MapEbayAccountEndpoints();
api.MapPriceSuggestionEndpoints();

app.Run();

public partial class Program;
