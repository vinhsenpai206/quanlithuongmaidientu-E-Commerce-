using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Data.SqlClient;
using Microsoft.IdentityModel.Tokens;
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
builder.Services.AddScoped<IProductRepository>(_ => new ProductRepository(dbConnection));
builder.Services.AddScoped<IInventoryRepository>(_ => new InventoryRepository(dbConnection));
builder.Services.AddSingleton<ISecurityService>(_ => new SecurityService(
    builder.Configuration["Jwt:Key"]!,
    builder.Configuration["Jwt:Issuer"]!,
    builder.Configuration["Jwt:Audience"]!));
builder.Services.AddScoped<AuthService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)),
            RoleClaimType = "role",
            ClockSkew = TimeSpan.FromSeconds(30)
        };
        options.Events = new JwtBearerEvents
        {
            // Đăng xuất hoặc khóa tài khoản thì token cũ hết hiệu lực
            OnTokenValidated = async context =>
            {
                var users = context.HttpContext.RequestServices.GetRequiredService<IUserRepository>();
                var id = context.Principal?.FindFirst("sub")?.Value;
                var user = long.TryParse(id, out var userId) ? await users.GetByIdAsync(userId) : null;

                if (user is null || !user.IsActive ||
                    context.Principal?.FindFirst("ver")?.Value != user.TokenVersion.ToString())
                {
                    context.Fail("Token đã hết hiệu lực");
                }
            }
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Phục vụ trang web trong thư mục wwwroot
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.MapGet("/health/db", async (CancellationToken cancellationToken) =>
{
    await using var connection = new SqlConnection(dbConnection);
    await connection.OpenAsync(cancellationToken);
    return Results.Ok(new { status = "Healthy", database = connection.Database });
});

app.Run();