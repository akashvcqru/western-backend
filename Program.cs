using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using western_backend;
using western_backend.Models;

var builder = WebApplication.CreateBuilder(args);

// Add Connection String & DbContext
var connectionString = builder.Configuration.GetConnectionString("constr") ?? throw new InvalidOperationException("Connection string 'constr' not found.");

if (args.Contains("--migrate"))
{
    var sqlitePath = args.FirstOrDefault(a => a.StartsWith("--sqlite-db-path="))?.Split('=')[1];
    if (string.IsNullOrEmpty(sqlitePath))
    {
        throw new InvalidOperationException("SQLite source database path must be specified using --sqlite-db-path=<path> when running migration.");
    }
    
    DataMigrator.Migrate($"Data Source={sqlitePath}", connectionString);
    return;
}

if (args.Contains("--generate-schema"))
{
    var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
    // Use SQL Server configuration to ensure generating SQL Server compatible schema creation script
    optionsBuilder.UseSqlServer(connectionString);
    using var db = new AppDbContext(optionsBuilder.Options);
    var schema = db.Database.GenerateCreateScript();
    File.WriteAllText("schema.sql", schema);
    Console.WriteLine("[Schema] SQL Server compatible schema script written to schema.sql");
    return;
}

if (args.Contains("--sync-seo"))
{
    var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
    // Detect SQLite vs SQL Server connection string format
    if (connectionString.Contains("Data Source=") && connectionString.Contains(".db"))
    {
        optionsBuilder.UseSqlite(connectionString);
    }
    else
    {
        optionsBuilder.UseSqlServer(connectionString);
    }
    
    using var db = new AppDbContext(optionsBuilder.Options);
    Console.WriteLine("[SEO Sync] Starting database SEO meta tag synchronization...");
    SeoSyncer.Sync(db).GetAwaiter().GetResult();
    Console.WriteLine("[SEO Sync] Completed SEO meta tag synchronization.");
    return;
}

builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (connectionString.Contains("Data Source=") && (connectionString.Contains(".db") || connectionString.Contains("sqlite", StringComparison.OrdinalIgnoreCase)))
    {
        options.UseSqlite(connectionString);
    }
    else
    {
        options.UseSqlServer(connectionString);
    }
});

// Add CORS policy
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Configure JWT Authentication
var jwtSettings = builder.Configuration.GetSection("Jwt");
var secretKey = jwtSettings["Secret"] ?? "SuperSecretKeyEnsureThisIsAtLeast32CharactersLongToAvoidCryptographicExceptions!";
var issuer = jwtSettings["Issuer"] ?? "http://localhost:5073";
var audience = jwtSettings["Audience"] ?? "http://localhost:3000";

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = issuer,
        ValidAudience = audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey))
    };
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    });
builder.Services.AddEndpointsApiExplorer();

// Configure Swagger with JWT Bearer support
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo { Title = "Western CMS API", Version = "v1" });
    
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Enter 'Bearer {token}' in the text box below.",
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

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment() || true) // Enable Swagger in all environments for ease of review
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Western CMS API v1");
    });
}

app.UseCors("AllowAll");

// Configure Static Files for serving uploads
var wwwrootPath = Path.Combine(app.Environment.ContentRootPath, "wwwroot");
if (!Directory.Exists(wwwrootPath))
{
    Directory.CreateDirectory(wwwrootPath);
}
app.UseStaticFiles(); // Default wwwroot
var uploadsPath = Path.Combine(app.Environment.ContentRootPath, "uploads");
if (!Directory.Exists(uploadsPath))
{
    Directory.CreateDirectory(uploadsPath);
}

// Redirect missing uploads to staging domain
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/uploads", out var remaining))
    {
        var physicalPath = Path.Combine(uploadsPath, remaining.Value.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(physicalPath))
        {
            context.Response.Redirect($"https://western.vcqru.com/uploads{remaining}");
            return;
        }
    }
    await next();
});

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(uploadsPath),
    RequestPath = "/uploads"
});

// app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Execute Seeding on Startup
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var db = services.GetRequiredService<AppDbContext>();
        
        // Resolve frontend data path
        var dataPath = @"d:\Aditya\western\western-frontend\src\data";
        if (!Directory.Exists(dataPath))
        {
            dataPath = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "western-frontend", "src", "data"));
        }
        
        var isSqlite = db.Database.IsSqlite();
        Console.WriteLine($"[Seeding] Seeding {(isSqlite ? "SQLite" : "SQL Server")} database from source path: {dataPath}");
        try
        {
            Console.WriteLine("[Diagnostic] Querying Settings keys and lengths...");
            var settingsKeys = db.Settings.Select(s => new { s.Key, Length = s.Value != null ? s.Value.Length : 0 }).ToList();
            foreach (var sk in settingsKeys)
            {
                Console.WriteLine($"[Diagnostic] Key: {sk.Key}, Length: {sk.Length}");
            }
        }
        catch (Exception diagEx)
        {
            Console.WriteLine($"[Diagnostic] Error querying settings keys: {diagEx.Message}");
        }
        DbInitializer.Initialize(db, dataPath);
        Console.WriteLine("[Seeding] Database initialization & seeding completed successfully.");
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while seeding the database.");
    }
}

app.Run();
