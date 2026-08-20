using ChubbClaims.Api.Data;
using ChubbClaims.Api.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// SQLite file lives alongside the app - zero external setup required to run this locally.
builder.Services.AddDbContext<ClaimsDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("Default") ?? "Data Source=chubbclaims.db",
        sqliteOptions => sqliteOptions.MaxBatchSize(1)));

builder.Services.AddScoped<IClaimsService, ClaimsService>();

var app = builder.Build();

// Ensure the DB file + schema exist on startup, and seed a couple of reference
// records so the app is immediately demoable without manual setup.
// EnsureCreated (not migrations) is a deliberate choice for this assessment's
// time cap - see AI_JOURNAL.md for the migrations-vs-EnsureCreated trade-off.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
    db.Database.EnsureCreated();
    db.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;"); // added fix for SQLite bug 
    DevSeeder.SeedIfEmpty(db);
}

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
