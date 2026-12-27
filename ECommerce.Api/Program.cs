using Microsoft.Data.SqlClient;
using ECommerce.Application;
using ECommerce.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();

var dbConnection = builder.Configuration.GetConnectionString("DefaultConnection")!;
builder.Services.AddScoped<IUserRepository>(_ => new UserRepository(dbConnection));
builder.Services.AddSingleton<ISecurityService>(_ => new SecurityService(
    builder.Configuration["Jwt:Key"]!,
    builder.Configuration["Jwt:Issuer"]!,
    builder.Configuration["Jwt:Audience"]!));

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();

app.MapControllers();

app.MapGet("/health/db", async (IConfiguration config, CancellationToken cancellationToken) =>
{
    var connectionString = config.GetConnectionString("DefaultConnection");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        return Results.Problem(
            title: "Missing ConnectionStrings:DefaultConnection",
            statusCode: StatusCodes.Status500InternalServerError);
    }

    await using var connection = new SqlConnection(connectionString);
    await connection.OpenAsync(cancellationToken);

    return Results.Ok(new
    {
        status = "Healthy",
        database = connection.Database
    });
});

app.Run();