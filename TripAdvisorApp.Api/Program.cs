// TripAdvisorApp.Api/Program.cs
using AutoMapper; // For AutoMapper configuration
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Serilog;

// Using statements for your application layers
using TripAdvisorApp.Application.MappingProfiles;
using TripAdvisorApp.Application.Services;
using Microsoft.Extensions.Caching.Distributed;
using StackExchange.Redis;
using TripAdvisorApp.Domain.Interfaces;
using TripAdvisorApp.Infrastructure.Data;
using TripAdvisorApp.Infrastructure.Repositories;
using TripAdvisorApp.Infrastructure.Services;
using TripAdvisorApp.Infrastructure.Options;
using TripAdvisorApp.Application.Services;

Log.Logger = new LoggerConfiguration()
        .ReadFrom.Configuration(new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"}.json", optional: true)
            .Build())
        .Enrich.FromLogContext()
        .WriteTo.Console() // Always write to console during startup for immediate feedback
        .CreateLogger();

Log.Information("Starting TripAdvisorApp API host...");

var builder = WebApplication.CreateBuilder(args);

// This tells Npgsql to treat DateTimeKind.Unspecified as UTC when sending to PostgreSQL.
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", false);

// Add services to the container.
var services = builder.Services;

// Configure CORS: allowed origins can be set in configuration under "Frontend:AllowedOrigins"
var allowedOrigins = builder.Configuration.GetSection("Frontend:AllowedOrigins").Get<string[]>() ?? new[] { "http://localhost:3000" };
services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("TripAdvisorAppConnection")));

// Update the MapperConfiguration instantiation to use a constructor that takes a configuration action
var mapperConfig = new MapperConfiguration(cfg =>
{
    cfg.AddProfile<MappingProfile>();
});

IMapper mapper = mapperConfig.CreateMapper();

services.AddSingleton(mapper); // Register AutoMapper as a singleton

// Register UnitOfWork and all concrete repositories
services.AddScoped<IUnitOfWork, UnitOfWork>();
services.AddScoped<IUserRepository, UserRepository>();
services.AddScoped<IBienRepository, BienRepository>();
services.AddScoped<IAnnonceRepository, AnnonceRepository>();
services.AddScoped<IMediumRepository, MediumRepository>();
services.AddScoped<IReservationRepository, ReservationRepository>();

// Register Application Services
services.AddScoped<IUserService, UserService>();
services.AddScoped<IBienService, BienService>();
services.AddScoped<IAnnonceService, AnnonceService>();
services.AddScoped<IMediumService, MediumService>();
services.AddScoped<IReservationService, ReservationService>();

// MinIO storage configuration and registration
// NOTE: Install the Minio NuGet package in the Infrastructure project:
// dotnet add TripAdvisorApp.Infrastructure/TripAdvisorApp.Infrastructure.csproj package Minio
builder.Services.Configure<MinioOptions>(builder.Configuration.GetSection("Minio"));
services.AddSingleton<IStorageService, MinioStorageService>();

// SMTP (MailKit) email configuration and registration
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Smtp"));
services.AddScoped<IEmailService, SmtpEmailService>();

// RabbitMQ email queue publisher and background consumer
builder.Services.Configure<TripAdvisorApp.Infrastructure.Options.RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));
services.AddSingleton<TripAdvisorApp.Application.Services.IEmailQueue, TripAdvisorApp.Infrastructure.Services.RabbitMqEmailQueue>();
services.AddHostedService<TripAdvisorApp.Infrastructure.Services.BackgroundEmailConsumerRabbitMq>();

// Redis cache configuration
var redisConfig = builder.Configuration.GetSection("Redis")["Configuration"];
if (!string.IsNullOrWhiteSpace(redisConfig))
{
    services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration = redisConfig;
        options.InstanceName = builder.Configuration.GetSection("Redis")["InstanceName"] ?? "TripAdvisorApp_";
    });

    // Register low-level ConnectionMultiplexer if other parts need it
    services.AddSingleton<IConnectionMultiplexer>(sp => ConnectionMultiplexer.Connect(redisConfig));
}

// Add Controllers
services.AddControllers();

// Add JWT Configuration
var jwtSettings = builder.Configuration.GetSection("Jwt");
var jwtKey = Encoding.ASCII.GetBytes(jwtSettings["Key"] ?? throw new InvalidOperationException("JWT Secret Key is not configured."));

services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false; // Set to true in production!
    options.SaveToken = true; // Saves the token in AuthenticationProperties
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true, // Validate the signature of the token
        IssuerSigningKey = new SymmetricSecurityKey(jwtKey), // The key used to sign the token
        ValidateIssuer = true, // Validate the issuer of the token
        ValidIssuer = jwtSettings["Issuer"], // The valid issuer (from appsettings.json)
        ValidateAudience = true, // Validate the audience of the token
        ValidAudience = jwtSettings["Audience"], // The valid audience (from appsettings.json)
        ValidateLifetime = true, // Validate the token's expiration and notBefore claims
        ClockSkew = TimeSpan.Zero // No leeway for expiration times
    };
});

services.AddAuthorization();
services.AddResponseCompression(options =>
{
    options.EnableForHttps = false; // Optional: enable compression over HTTPS
    // You can also specify MimeTypes here if needed
});

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
services.AddEndpointsApiExplorer();
services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "TripAdvisorApp API", Version = "v1" });

    // --- Configure Swagger to support JWT (Bearer Token) ---
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

app.Use(async (context, next) =>
{
    var path = context.Request.Path.Value;
    // Exclude the main swagger JSON file and the Swagger UI assets path
    if (path != null && (path.Contains("swagger.json") || path.StartsWith("/swagger")))
    {
        await next();
        return;
    }

    await next();
});

// --- Place the UseResponseCompression AFTER the selective bypass middleware ---
app.UseResponseCompression(); 

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    // IMPORTANT: Developer Exception Page should be very early to catch all exceptions
    app.UseDeveloperExceptionPage();
    app.UseSwagger(); // Use Swagger middleware
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "TripAdvisorApp.Api v1")); // Use Swagger UI
}

app.UseHttpsRedirection(); // Keep this for security, but it's after dev page now

app.UseRouting(); // Routing must be before MapControllers()

// Enable CORS for frontend
app.UseCors("AllowFrontend");

// Authentication/Authorization
app.UseAuthentication(); 
app.UseAuthorization();

app.MapControllers();

// Apply migrations on startup (for development/testing, production might use separate tools)
// This is a common point of failure if DB connection or migrations are bad.
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    dbContext.Database.Migrate();
}

app.Run();
