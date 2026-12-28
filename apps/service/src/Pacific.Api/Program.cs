using Pacific.Api;
using Pacific.Core;

// An operator command, which runs instead of the API. It reads configuration as the API does.
if (args is ["create-user", .. var options])
{
    return await CreateUserCommand.RunAsync(
        options, WebApplication.CreateBuilder().Configuration, PasswordInput.Read, Console.Out, Console.Error);
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddSingleton(services => PepperConfiguration.Read(services.GetRequiredService<IConfiguration>()));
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
return 0;
