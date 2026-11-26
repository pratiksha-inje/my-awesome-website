using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using UrbanMart.Application;
using UrbanMart.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
var key = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("Set Jwt__Key to the commerce API signing key.");
if (Encoding.UTF8.GetByteCount(key) < 32) throw new InvalidOperationException("JWT signing key is too short.");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true, IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
        ValidateIssuer = true, ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "UrbanMart",
        ValidateAudience = true, ValidAudience = builder.Configuration["Jwt:Audience"] ?? "UrbanMart.Storefront",
        ValidateLifetime = true, ClockSkew = TimeSpan.FromSeconds(15), RoleClaimType = "role"
    };
});
builder.Services.AddAuthorization();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDbContext<StoreDb>(o => o.UseSqlServer(builder.Configuration.GetConnectionString("Store")
    ?? throw new InvalidOperationException("Set ConnectionStrings__Store.")));
builder.Services.AddScoped<IJournalPostingService, JournalPostingService>();
builder.Services.AddScoped<AccountingService>();
builder.Services.AddScoped<FinancialReports>();
builder.Services.AddScoped<B2BService>();
builder.Services.AddScoped<ICommerceReader, CommerceReader>();
builder.Services.AddMcpServer().WithHttpTransport().WithToolsFromAssembly();
var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapMcp("/mcp").RequireAuthorization();
app.Run();
