using GpMarket.Api.Data;
using GpMarket.Api.Repositories;
using GpMarket.Api.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("Postgres")));

// Repositories e Services
builder.Services.AddScoped<IBarracaRepository, BarracaRepository>();
builder.Services.AddScoped<IBarracaService, BarracaService>();
builder.Services.AddScoped<IBarracaItemRepository, BarracaItemRepository>();
builder.Services.AddScoped<IBarracaItemService, BarracaItemService>();
builder.Services.AddScoped<IAluguelRepository, AluguelRepository>();
builder.Services.AddScoped<IAluguelService, AluguelService>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Libera o app mobile (Expo) em desenvolvimento
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// O esquema do banco é versionado com Flyway (database/migrations).
// O EF Core é usado apenas como ORM: não gera nem aplica migrations.

app.UseCors();
app.MapControllers();

app.Run();
