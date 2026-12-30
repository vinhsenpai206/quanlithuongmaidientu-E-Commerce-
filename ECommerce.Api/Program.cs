using Microsoft.Data.SqlClient;
using ECommerce.Application;
using ECommerce.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();

var dbConnection = builder.Configuration.GetConnectionString("DefaultConnection")!;
builder.Services.AddScoped<IUserRepository>(_ => new UserRepository(dbConnection));
builder.Services.AddScoped<IRefreshTokenRepository>(_ => new RefreshTokenRepository(dbConnection));
builder.Services.AddSingleton<ISecurityService>(_ => new SecurityService(
    builder.Configuration["Jwt:Key"]!,
    builder.Configuration["Jwt:Issuer"]!,
    builder.Configuration["Jwt:Audience"]!));
builder.Services.AddScoped<AuthService>();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();
app.MapControllers();

app.MapGet("/health/db", async (CancellationToken cancellationToken) =>
{
    await using var connection = new SqlConnection(dbConnection);
    await connection.OpenAsync(cancellationToken);
    return Results.Ok(new { status = "Healthy", database = connection.Database });
});

app.Run();