
using API.BackgroundServices;
using API.ExceptionsHandlers;
using API.Extensions;
using API.Hubs;
using API.Mappings;
using API.SwaggerConfigurations;
using Application;
using Asp.Versioning;
using Asp.Versioning.ApiExplorer;
using Infrastructure;
using Infrastructure.Persistence.Seeding;
using Mapster;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Serilog;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Reflection;

namespace API
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            #region Serilog
            IConfiguration configuration = new ConfigurationBuilder()
                .AddJsonFile("appsettings.json")
                .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"}.json", true)
                .Build();

            Log.Logger = new LoggerConfiguration()
                        .ReadFrom.Configuration(configuration)
                        .CreateLogger();
            #endregion
           
            try
            {
                Log.Information("Starting web application");

                var builder = WebApplication.CreateBuilder(args);
            
                // Add services of Other Projects
                builder.Services.AddInfrastructureRegisteration(builder.Configuration);
                builder.Services.AddApplicationRegistrations();

                // add the problem details middleware and the global exception handler
                builder.Services.AddProblemDetails();
                builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
            
                // Add services to the container.
                builder.Services.AddControllers();
                builder.Services.AddEndpointsApiExplorer();

                // add Mapster configurations for the API layer
                builder.Services.AddApiMappings();         // Request -> Command configs (API)
                builder.Services.AddMapster();             // once: registers IMapper using GlobalSettings
                builder.Services.AddApiSignalR();
                builder.Services.AddHostedService<ExamSessionExpiryBackgroundService>();
                builder.Services.AddHostedService<ExamSessionStartBackgroundService>();

                #region Swagger
                builder.Services.AddApiVersioning(options =>
                {
                    options.DefaultApiVersion = new ApiVersion(1, 0);
                    options.AssumeDefaultVersionWhenUnspecified = true;
                    options.ReportApiVersions = true;
                    //options.ApiVersionReader = ApiVersionReader.Combine(new HeaderApiVersionReader("x-version"));
                }).AddApiExplorer( options =>
                {
                    options.GroupNameFormat = "'v'VVV";
                    options.SubstituteApiVersionInUrl = true;
                });


                builder.Services.AddSwaggerGen(options =>
                {
                    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
                    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
                    options.IncludeXmlComments(xmlPath);
                    // 1. Add the "Authorize" button to Swagger UI
                    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                    {
                        Name = "Authorization",
                        Type = SecuritySchemeType.Http,
                        Scheme = "Bearer",
                        BearerFormat = "JWT",
                        In = ParameterLocation.Header,
                        Description = "Enter your JWT token directly below.\n\nExample: eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
                    });

                    // 2. Require the token for all API endpoints
                    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
                    {
                        {
                            new OpenApiSecuritySchemeReference("Bearer", document),
                            []
                        }
                    });
                });
                builder.Services.AddTransient<IConfigureOptions<SwaggerGenOptions>, ConfigureSwaggerOptions>();

                #endregion


                // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
                builder.Services.AddOpenApi();

                var app = builder.Build();

                // Configure the HTTP request pipeline.
                if (app.Environment.IsDevelopment())
                {
                    await app.Services.SeedDevelopmentDatabaseAsync();

                    app.MapOpenApi();

                    #region Swagger
                    app.UseSwagger();
                    app.UseSwaggerUI(options =>
                    {
                        var provider = app.Services.GetRequiredService<IApiVersionDescriptionProvider>();
                        foreach (var desc in provider.ApiVersionDescriptions)
                        {
                            options.SwaggerEndpoint($"/swagger/{desc.GroupName}/swagger.json",
                                                    desc.GroupName.ToUpperInvariant());
                        }
                    });
                    #endregion

                }

                app.UseHttpsRedirection();

                app.UseAuthentication();
                app.UseAuthorization();
              
                app.UseExceptionHandler();

                app.MapControllers();
                app.MapHub<AlertHub>(AlertHubConstants.HubRoute);
                app.MapHub<ExamSessionHub>(ExamSessionHubConstants.HubRoute);

                await app.RunAsync();

            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "Application terminated unexpectedly");
            }
            finally
            {
                Log.CloseAndFlush();
            }

        }
    }
}
