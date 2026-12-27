using Microsoft.AspNetCore.Mvc;
using TutoringApi.Data;

var builder = WebApplication.CreateBuilder(args);

var dataFile = Path.Combine(builder.Environment.ContentRootPath, builder.Configuration["DataFile"] ?? "data.json");
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(new Store(dataFile, TimeProvider.System.GetUtcNow().UtcDateTime));

// Unreadable input gets the same { error } shape as our own checks, which React displays.
builder.Services.AddControllers().ConfigureApiBehaviorOptions(o =>
    o.InvalidModelStateResponseFactory = _ =>
        new BadRequestObjectResult(new { error = "The request is not valid." }));

var app = builder.Build();

app.MapControllers();

app.Run();
