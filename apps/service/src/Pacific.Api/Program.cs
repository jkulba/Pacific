using Microsoft.EntityFrameworkCore;
using Pacific.Api;
using Pacific.Core.Accounts;
using Pacific.Core.Authentication;
using Pacific.Core.Passwords;
using Pacific.Infrastructure;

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
builder.Services.AddDbContext<PacificDbContext>((services, options) =>
    options.UseSqlServer(DatabaseConfiguration.Read(services.GetRequiredService<IConfiguration>())));
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<SignIn>();
builder.Services.AddSessionCookie();
builder.Services.AddLoginRateLimit();

var app = builder.Build();

// Read these settings now, so that a missing or malformed one stops the API at startup.
app.Services.GetRequiredService<PepperKeys>();
DatabaseConfiguration.Read(app.Configuration);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCsrfHeader();
app.UseAuthentication();
app.UseAuthorization();
// After the CSRF check, so that another site can't use up the limit.
app.UseRateLimiter();

app.MapHealthChecks("/health");
app.MapAuthEndpoints();

app.Run();
return 0;
