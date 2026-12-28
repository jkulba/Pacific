using Pacific.Core;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddSingleton(services =>
{
    var pepper = services.GetRequiredService<IConfiguration>().GetSection("Auth:Pepper");
    return PepperKeys.Parse(
        pepper["CurrentKeyId"],
        pepper.GetSection("Keys").GetChildren().ToDictionary(key => key.Key, key => key.Value));
});
builder.Services.AddSingleton<PepperedPasswordHasher>();

var app = builder.Build();

// Read the pepper keys now, so that a missing or malformed key stops the API at startup.
app.Services.GetRequiredService<PepperKeys>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapHealthChecks("/health");

app.Run();
