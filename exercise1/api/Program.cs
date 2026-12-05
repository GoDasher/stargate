using Microsoft.EntityFrameworkCore;
using Serilog;
using StargateAPI.Business.Commands;
using StargateAPI.Business.Data;
using StargateAPI.ExceptionHandling;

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
    cfg.RegisterServicesFromAssemblies(typeof(Program).Assembly);
});

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Replaces the default logging, so every ILogger<T> writes through Serilog. Sinks and minimum
// levels come from the "Serilog" section of appsettings.json.
builder.Services.AddSerilog((services, configuration) => configuration
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services));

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

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
