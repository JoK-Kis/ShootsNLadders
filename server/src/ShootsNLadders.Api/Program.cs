using DotNetEnv;
using Microsoft.EntityFrameworkCore;
using ShootsNLadders.Core.Interfaces;
using ShootsNLadders.Core.Services;
using ShootsNLadders.Infrastructure.Data;
using ShootsNLadders.Infrastructure.Repositories;

Env.TraversePath().NoClobber().Load();

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "ConnectionStrings:Default is not configured. Copy server/.env.example to server/.env and fill it in.");
}

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
// Must be the same AppDbContext instance, or saves silently do nothing.
builder.Services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());

builder.Services.AddScoped<IEntryRepository, EntryRepository>();
builder.Services.AddScoped<IEntryService, EntryService>();

builder.Services.AddSingleton(TimeProvider.System);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();

app.Run();
