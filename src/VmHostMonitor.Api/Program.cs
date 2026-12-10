using System.Text.Json.Serialization;
using VmHostMonitor.Api.Endpoints;
using VmHostMonitor.Api.ErrorHandling;
using VmHostMonitor.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

app.UseExceptionHandler();
app.MapOpenApi();
app.MapVmEndpoints();
app.MapHostEndpoints();

app.Run();