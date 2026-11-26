using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using UrbanMart.Api;
using UrbanMart.Application;
using UrbanMart.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog((context, logger) => logger
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext().WriteTo.Console());
var connection = builder.Configuration.GetConnectionString("Store")
    ?? throw new InvalidOperationException("Set ConnectionStrings__Store.");
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) && builder.Environment.IsDevelopment())
    jwtKey = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
if (jwtKey is null || Encoding.UTF8.GetByteCount(jwtKey) < 32)
    throw new InvalidOperationException("Configure a JWT key of at least 32 bytes.");
var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
var issuer = builder.Configuration["Jwt:Issuer"] ?? "UrbanMart";
var audience = builder.Configuration["Jwt:Audience"] ?? "UrbanMart.Storefront";
builder.Services.AddSingleton(new TokenService(signingKey, issuer, audience));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDbContext<StoreDb>(options => options.UseSqlServer(connection));
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
builder.Services.AddScoped<IPaymentGateway, RazorpayGateway>();
builder.Services.AddScoped<OtpService>();
builder.Services.AddScoped<CheckoutService>();
builder.Services.AddScoped<IJournalPostingService, JournalPostingService>();
builder.Services.AddScoped<AccountingService>();
builder.Services.AddScoped<FinancialReports>();
builder.Services.AddScoped<B2BService>();
 builder.Services.AddScoped<SettlementService>();
builder.Services.AddScoped<IValidator<EmailRequest>, EmailValidator>();
builder.Services.AddScoped<IValidator<VerifyOtpRequest>, OtpValidator>();
builder.Services.AddScoped<IValidator<CartItemRequest>, CartItemValidator>();
builder.Services.AddScoped<IValidator<AddressRequest>, AddressValidator>();
builder.Services.AddScoped<IValidator<VerifyPaymentRequest>, PaymentValidator>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = signingKey,
        ValidateIssuer = true,
        ValidIssuer = issuer,
        ValidateAudience = true,
        ValidAudience = audience,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(15),
        NameClaimType = "email",
        RoleClaimType = "role"
    };
});
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Customer", policy => policy.RequireRole("Customer"))
    .AddPolicy("B2B", policy => policy.RequireRole("Buyer", "Approver"))
    .AddPolicy("AccountingAdmin", policy => policy.RequireRole("AccountingAdmin"));
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(builder.Configuration["Storefront:Origin"] ?? "http://localhost:4201")
    .AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("otp", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            Window = TimeSpan.FromMinutes(1), PermitLimit = 10, QueueLimit = 0
        }));
});
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
    context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "UrbanMart API", Version = "v1" });
    var scheme = new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT",
        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
    };
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT"
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement { [scheme] = [] });
});

var app = builder.Build();
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Correlation-Id"] = context.TraceIdentifier;
    await next(context);
});
app.UseSerilogRequestLogging(options => options.EnrichDiagnosticContext = (diagnostic, context) =>
    diagnostic.Set("CorrelationId", context.TraceIdentifier));
app.UseExceptionHandler(errorApp => errorApp.Run(async ctx =>
{
    var error = ctx.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;
    var status = error switch
    {
        CreditLimitException => 409,
        ValidationException => 400,
        UnauthorizedAccessException => 403,
        _ => 500
    };
    var title = error is CreditLimitException or ValidationException ? error.Message : "The request could not be completed.";
    await Results.Problem(statusCode: status, title: title,
        extensions: new Dictionary<string, object?> { ["traceId"] = ctx.TraceIdentifier }).ExecuteAsync(ctx);
}));
app.UseStatusCodePages();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapUrbanMart();
app.MapErp();
await app.RunAsync();

public partial class Program;
