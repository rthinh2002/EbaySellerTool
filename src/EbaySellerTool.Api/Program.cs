using System.Text.Json.Serialization;
using EbaySellerTool.Api.Batches;
using EbaySellerTool.Api.Data;
using EbaySellerTool.Api.Runs;
using EbaySellerTool.Api.Status;
using EbaySellerTool.Core.DependencyInjection;
using EbaySellerTool.Storage;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddUserSecrets<Program>(optional: true);
builder.Configuration.AddUserSettings();

builder.Services.AddEbaySellerToolCore(builder.Configuration);
builder.Services.AddLocalStorage();
builder.Services.AddDbContext<SellerToolDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("EbaySellerTool")));

builder.Services.AddSingleton<BatchEvaluator>();
builder.Services.AddSingleton<BatchMapper>();
builder.Services.AddScoped<BatchService>();

builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();

// The schema is owned by the EbaySellerTool.Migrations project; run it before starting the API.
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
api.MapRunEndpoints();

app.Run();

public partial class Program;
