using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using PagueVeloz.Api.Extensions;
using PagueVeloz.Api.Middleware;
using PagueVeloz.Infrastructure.Data;
using Serilog;
using System.Reflection;
using System.Text;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.File("logs/pague-veloz-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog();

    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "PagueVeloz API",
            Version = "v1",
            Description = "API de processamento de transações financeiras - Desafio Técnico PagueVeloz",
            Contact = new OpenApiContact
            {
                Name = "PagueVeloz",
                Email = "contato@pagueveloz.com"
            }
        });

        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Description = "JWT Authorization header usando Bearer scheme. Exemplo: \"Authorization: Bearer {token}\"",
            Name = "Authorization",
            In = ParameterLocation.Header,
            Type = SecuritySchemeType.ApiKey,
            Scheme = "Bearer"
        });

        options.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                },
                Array.Empty<string>()
            }
        });

        var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
        var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
        if (File.Exists(xmlPath))
        {
            options.IncludeXmlComments(xmlPath);
        }
    });

    if (builder.Environment.EnvironmentName == "Testing")
    {
        builder.Services.AddDbContext<PagueVelozDbContext>(options =>
            options.UseInMemoryDatabase("TestDatabase"));
    }
    else
    {
        builder.Services.AddDbContext<PagueVelozDbContext>(options =>
            options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
    }

    builder.Services.AddApplicationServices();
    builder.Services.AddInfrastructureServices(builder.Configuration);

    builder.Services.AddHealthChecks()
        .AddDbContextCheck<PagueVelozDbContext>();

    var jwtKey = builder.Configuration["Jwt:SecretKey"] ?? builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("JWT Key não configurada");
    var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "PagueVeloz";
    var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "PagueVelozApi";
    var key = Encoding.ASCII.GetBytes(jwtKey);

    builder.Services.AddAuthentication(x =>
    {
        x.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        x.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(x =>
    {
        x.RequireHttpsMetadata = false;
        x.SaveToken = true;
        x.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(key),
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });

    var app = builder.Build();

    if (app.Environment.EnvironmentName != "Testing")
    {
        using (var scope = app.Services.CreateScope())
        {
            var services = scope.ServiceProvider;
            try
            {
                var context = services.GetRequiredService<PagueVelozDbContext>();
                Log.Information("Verificando e aplicando migrations do banco de dados...");
                context.Database.Migrate();
                Log.Information("Migrations aplicadas com sucesso!");
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Erro ao aplicar migrations do banco de dados");
                throw;
            }
        }
    }

    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "PagueVeloz API v1");
        options.RoutePrefix = "swagger";
        options.DocumentTitle = "PagueVeloz API - Documentação";
    });

    app.UseHttpsRedirection();
    app.UseMiddleware<GlobalExceptionMiddleware>();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapHealthChecks("/health");
    app.MapControllers();

    Log.Information("Aplicação iniciada com sucesso");
    
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Aplicação falhou durante a inicialização");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program { }
