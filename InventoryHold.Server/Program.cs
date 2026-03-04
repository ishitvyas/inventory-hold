using InventoryHold.Domain.Repositories;
using InventoryHold.Domain.Services;
using InventoryHold.Infrastructure;
using InventoryHold.Infrastructure.Messaging;
using InventoryHold.Server.Configuration;
using InventoryHold.Server.Messaging;
using System.Text.Json.Serialization;
using MassTransit;

var builder = WebApplication.CreateBuilder(args);

var corsSection = builder.Configuration.GetSection("Cors:AllowedOrigins");
var allowedOrigins = corsSection.Get<string[]>()
    ?? (corsSection.Get<string>()?.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? []);
if (allowedOrigins.Length > 0)
{
    builder.Services.AddCors(options =>
    {
        options.AddDefaultPolicy(policy =>
        {
            policy.WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod();
        });
    });
}

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();

builder.Services.AddInventoryHoldInfrastructure(builder.Configuration);

builder.Services.AddScoped<IHoldService, HoldService>();
builder.Services.AddScoped<IInventoryService, InventoryService>();

var rabbitMqOptions = builder.Configuration.GetSection(RabbitMQOptions.SectionName).Get<RabbitMQOptions>();
if (rabbitMqOptions is { Host: not null and not "" })
{
    builder.Services.AddMassTransit(x =>
    {
        x.UsingRabbitMq((context, cfg) =>
        {
            cfg.Host(rabbitMqOptions.Host, rabbitMqOptions.VirtualHost ?? "/", h =>
            {
                if (!string.IsNullOrEmpty(rabbitMqOptions.Username))
                    h.Username(rabbitMqOptions.Username);
                if (!string.IsNullOrEmpty(rabbitMqOptions.Password))
                    h.Password(rabbitMqOptions.Password);
            });
            cfg.ConfigureEndpoints(context);
        });
    });
    builder.Services.AddScoped<IHoldEventPublisher, HoldEventPublisher>();
}
else
{
    builder.Services.AddSingleton<IHoldEventPublisher, NullHoldEventPublisher>();
}

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var inventoryRepo = scope.ServiceProvider.GetRequiredService<IInventoryRepository>();
    await inventoryRepo.EnsureSeedDataAsync();
}

app.UseDefaultFiles();
app.MapStaticAssets();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (allowedOrigins.Length > 0)
    app.UseCors();

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.MapFallbackToFile("/index.html");

await app.RunAsync();
