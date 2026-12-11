
using Microsoft.EntityFrameworkCore;
using SmartPlantApi.Data;
using SmartPlantApi.Interfaces;
using SmartPlantApi.Repositories;
using SmartPlantApi.Services;
using System.Text.Json.Serialization;
using System.Net;

namespace SmartPlantApi
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // ============================================
            // CONTROLLERS AND JSON
            // ============================================

            builder.Services.AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.Converters.Add(
                        new JsonStringEnumConverter());
                });

            // ============================================
            // DATABASE
            // ============================================

            builder.Services.AddDbContext<SmartPlantDbContext>(
                options =>
                    options.UseSqlServer(
                        builder.Configuration.GetConnectionString(
                            "DefaultConnection")));

            // ============================================
            // REPOSITORIES
            // ============================================

            builder.Services.AddScoped<
                ISensorReadingRepository, SensorReadingRepository>();

            builder.Services.AddScoped<
                IPlantRepository, PlantRepository>();

            builder.Services.AddScoped<
                IPlantSettingsRepository, PlantSettingsRepository>();

            builder.Services.AddScoped<
                IWateringRepository, WateringRepository>();

            builder.Services.AddScoped<
                IWateringCommandRepository, WateringCommandRepository>();

            builder.Services.AddScoped<
                IDeviceStatusRepository, DeviceStatusRepository>();

            // ============================================
            // SERVICES
            // ============================================

            builder.Services.AddScoped<SensorReadingService>();
            builder.Services.AddScoped<PlantService>();
            builder.Services.AddScoped<PlantSettingsService>();
            builder.Services.AddScoped<WateringService>();
            builder.Services.AddScoped<LightControlService>();
            builder.Services.AddScoped<DeviceStatusService>();
            builder.Services.AddScoped<SystemStatusService>();

            // ============================================
            // EXTERNAL PLANT API
            // ============================================

            builder.Services.AddHttpClient<PlantApiService>(
                client =>
                {
                    client.Timeout = TimeSpan.FromSeconds(15);
                });

            // ============================================
            // SWAGGER
            // ============================================

            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            // ============================================
            // CORS
            // ============================================

            builder.Services.AddCors(options =>
            {
                options.AddPolicy("SmartPlantFrontend", policy =>
                {
                    policy.WithOrigins(
                        "http://127.0.0.1:5500",
                        "http://127.0.0.1:5501",
                        "http://localhost:5500",
                        "http://localhost:5501"
                    )
                    .AllowAnyHeader()
                    .AllowAnyMethod();
                });
            });

            var app = builder.Build();

            // ============================================
            // DEVELOPMENT AND RASPBERRY PI
            // ============================================

            if (app.Environment.IsDevelopment())
            {
                // Tillad kun localhost og Raspberry Pi
                app.Use(async (context, next) =>
                {
                    var remoteIp = context.Connection.RemoteIpAddress;

                    if (remoteIp?.IsIPv4MappedToIPv6 == true)
                    {
                        remoteIp = remoteIp.MapToIPv4();
                    }

                    bool isLocalhost =
                        remoteIp != null &&
                        IPAddress.IsLoopback(remoteIp);

                    if (!isLocalhost &&
                        !IsRaspberryPiRequest(context))
                    {
                        context.Response.StatusCode = 403;
                        return;
                    }

                    await next();
                });

                app.UseSwagger();
                app.UseSwaggerUI();

                // Raspberry Pi må bruge HTTP under lokal udvikling
                app.UseWhen(
                    context => !IsRaspberryPiRequest(context),
                    branch =>
                    {
                        branch.UseHttpsRedirection();
                    });
            }
            else
            {
                // Produktion skal fortsat bruge HTTPS
                app.UseHttpsRedirection();
            }

            // ============================================
            // MIDDLEWARE
            // ============================================

            app.UseDefaultFiles();
            app.UseStaticFiles();

            app.UseRouting();

            app.UseCors("SmartPlantFrontend");

            app.UseAuthorization();

            app.MapControllers();

            app.Run();

        }

        // ============================================
        // RASPBERRY PI CONNECTION
        // ============================================

        private static bool IsRaspberryPiRequest(
            HttpContext context)
        {
            var remoteIp = context.Connection.RemoteIpAddress;

            if (remoteIp?.IsIPv4MappedToIPv6 == true)
            {
                remoteIp = remoteIp.MapToIPv4();
            }

            return !context.Request.IsHttps &&
                   context.Connection.LocalPort == 5107 &&
                   remoteIp?.ToString() == "192.168.14.57";
        }
    }
}
