using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Configuration;
using StargateAPI.Business.Commands;
using StargateAPI.Business.Data;
using StargateAPI.Business.Queries;
using StargateAPI.ExceptionHandling;
using StargateAPI.Logging;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddDbContext<StargateContext>(options =>
{
    options.UseSqlite(builder.Configuration.GetConnectionString("StarbaseApiDatabase"));

    // EF Core seeds whenever migrations are applied, so keep sample data out of other environments.
    if (builder.Environment.IsDevelopment())
    {
        options.UseSeeding(StargateSeeder.Seed);
        options.UseAsyncSeeding(StargateSeeder.SeedAsync);
    }
});

builder.Services.AddMediatR(cfg =>
{
    cfg.AddRequestPreProcessor<CreatePersonPreProcessor>();
    cfg.AddRequestPreProcessor<UpdatePersonPreProcessor>();
    cfg.AddRequestPreProcessor<CreateAstronautDutyPreProcessor>();
    cfg.AddRequestPreProcessor<GetProcessLogsPreProcessor>();
    cfg.RegisterServicesFromAssemblies(typeof(Program).Assembly);
    cfg.AddOpenBehavior(typeof(RequestLoggingBehavior<,>));
});

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Replaces the default logging, so every ILogger<T> writes through Serilog. The console sink and
// minimum levels come from the "Serilog" section of appsettings.json. The database sink is added
// here because it needs the app's services to reach the database. preserveStaticLogger keeps this
// logger owned by the app instead of becoming the process-wide Log.Logger, so hosts running side
// by side (as the API tests do) each log to their own sinks and database.
builder.Services.AddSerilog((services, configuration) => configuration
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services)
    .WriteTo.Sink(
        new ProcessLogSink(services.GetRequiredService<IServiceScopeFactory>()),
        new BatchingOptions { BatchSizeLimit = 100, BufferingTimeLimit = TimeSpan.FromSeconds(2) }),
    preserveStaticLogger: true);

var app = builder.Build();

// First in the pipeline so it catches exceptions from everything after it. The empty options
// lambda is required without AddProblemDetails; GlobalExceptionHandler writes every response.
app.UseExceptionHandler(_ => { });

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    // In Development the UI's dev proxy calls the API over plain HTTP, and the http launch profile
    // has no HTTPS port, so redirection could only log a warning on every request.
    app.UseHttpsRedirection();
}

app.UseAuthorization();

app.MapControllers();

app.Run();
