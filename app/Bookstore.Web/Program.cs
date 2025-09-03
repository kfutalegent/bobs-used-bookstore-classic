
    using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Http;
using System.Data.Entity;
using Newtonsoft.Json;

    namespace Bookstore
    {
        public class Program
        {
            public static void Main(string[] args)
            {
                var builder = WebApplication.CreateBuilder(args);

                // Add connection string from Web.config
                builder.Configuration.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);
                builder.Configuration.AddEnvironmentVariables();

                // Store configuration in static ConfigurationManager
                ConfigurationManager.Configuration = builder.Configuration;

                // Store connection string in configuration
                var connectionString = builder.Configuration.GetConnectionString("BookstoreDatabaseConnection") ??
                    "Server=(localdb)\\MSSQLLocalDB;Initial Catalog=BookStoreClassic;MultipleActiveResultSets=true;Integrated Security=SSPI;";

                // Register DbContext factory for EF6
                builder.Services.AddSingleton<Func<DbContext>>(provider =>
                {
                    // This factory method will be used to create DbContext instances
                    return () => new DbContext(connectionString);
                });

                // Add application settings from Web.config
                builder.Services.Configure<AppSettings>(builder.Configuration.GetSection("AppSettings"));

                // Add services to the container (formerly ConfigureServices)
                builder.Services.AddControllersWithViews()
                    .AddNewtonsoftJson(options => {
                        options.SerializerSettings.ReferenceLoopHandling = ReferenceLoopHandling.Ignore;
                    });

                // Register areas
                builder.Services.AddMvc()
                    .AddMvcOptions(options => {
                        // Add any global filters here if needed
                    });

                // Add logging
                builder.Logging.AddConsole();
                builder.Logging.AddDebug();

                var app = builder.Build();

                // Configure the HTTP request pipeline (formerly Configure method)
                if (app.Environment.IsDevelopment())
                {
                    app.UseDeveloperExceptionPage();
                }
                else
                {
                    app.UseExceptionHandler("/Home/Error");
                    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                    app.UseHsts();
                }

                app.UseHttpsRedirection();
                app.UseStaticFiles();

                // Configure bundling and minification
                // In ASP.NET Core, bundling is typically handled by tools like WebPack, Gulp, etc.
// or by using the built-in bundling and minification features

                app.UseRouting();

                app.UseAuthorization();

                app.UseEndpoints(endpoints =>
                {
                    endpoints.MapControllerRoute(
                        name: "default",
                        pattern: "{controller=Home}/{action=Index}/{id?}");

                    // Add area registration routes if needed
                    endpoints.MapControllerRoute(
                        name: "areas",
                        pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");
                });

                // Configure client validation settings from Web.config
                app.Use(async (context, next) =>
                {
                    // Set client validation enabled
                    if (!context.Items.ContainsKey("ClientValidationEnabled"))
                    {
                        context.Items["ClientValidationEnabled"] = builder.Configuration["AppSettings:ClientValidationEnabled"] ?? "true";
                    }

                    await next();
                });

                // Global error handling
                app.Use(async (context, next) =>
                {
                    try
                    {
                        await next();
                    }
                    catch (Exception ex)
                    {
                        var logger = context.RequestServices.GetService<ILogger<Program>>();
                        logger?.LogError(ex, "Unhandled exception");
                        throw;
                    }
                });

                app.Run();
            }
        }

        public class ConfigurationManager
        {
            public static IConfiguration Configuration { get; set; }
        }

        public class AppSettings
        {
            public string Environment { get; set; }
            public string ServicesAuthentication { get; set; }
            public string ServicesDatabase { get; set; }
            public string ServicesFileService { get; set; }
            public string ServicesImageValidationService { get; set; }
            public string ServicesLoggingService { get; set; }
            public string AuthenticationCognitoLocalClientId { get; set; }
            public string AuthenticationCognitoAppRunnerClientId { get; set; }
            public string AuthenticationCognitoMetadataAddress { get; set; }
            public string AuthenticationCognitoCognitoDomain { get; set; }
            public string FilesBucketName { get; set; }
            public string FilesCloudFrontDomain { get; set; }
            public string ClientValidationEnabled { get; set; } = "true";
        }
    }