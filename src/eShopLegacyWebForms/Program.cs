
using eShopLegacyWebForms.Models;
using eShopLegacyWebForms.Models.Infrastructure;
using eShopLegacyWebForms.Modules;
using eShopLegacyWebForms.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Data.Entity;
using System.Diagnostics;
using System.Threading.Tasks;
using eShopLegacyWebForms.Components;
using Newtonsoft.Json;
using Autofac;
using Autofac.Extensions.DependencyInjection;

namespace eShopLegacyWebForms
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container
            builder.Services.AddRazorComponents()
                .AddInteractiveServerComponents();

            builder.Services.AddAntiforgery();
            builder.Services.AddDistributedMemoryCache();
            builder.Services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromMinutes(30);
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
            });

            // Configure database context
            var useMockData = builder.Configuration.GetValue<bool>("UseMockData");

            if (!useMockData)
            {
                // Configure connection string for EF6
                System.Configuration.ConfigurationManager.ConnectionStrings.Add(
                    new System.Configuration.ConnectionStringSettings(
                        "CatalogDBContext",
                        builder.Configuration.GetConnectionString("CatalogDBContext"),
                        "System.Data.SqlClient"));

                builder.Services.AddScoped<CatalogDBContext>();
                builder.Services.AddScoped<IDatabaseInitializer<CatalogDBContext>, CatalogDBInitializer>();
            }
            else
            {
                // Add mock services if needed
                builder.Services.AddScoped<ICatalogService, CatalogServiceMock>();
            }

            // Configure Autofac
            builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());
            builder.Host.ConfigureContainer<ContainerBuilder>(containerBuilder =>
            {
                // Register your Autofac modules here
                var useMockData = builder.Configuration.GetValue<bool>("UseMockData");
                containerBuilder.RegisterModule(new ApplicationModule(useMockData));
            });

            // Configure globalization
            builder.Services.Configure<RequestLocalizationOptions>(options =>
            {
                options.DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture("en-US");
            });

            // Configure logging
            builder.Logging.AddConsole();
            builder.Logging.AddDebug();

            // Add Application Insights if needed
            builder.Services.AddApplicationInsightsTelemetry();

            var app = builder.Build();

            // Configure the HTTP request pipeline
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();
            app.UseRouting();
            app.UseRequestLocalization();
            app.UseSession();

// Initialize database if not using mock data
            if (!useMockData)
            {
using (var scope = app.Services.CreateScope())
                {
                    var initializer = scope.ServiceProvider.GetService<IDatabaseInitializer<CatalogDBContext>>();
                    Database.SetInitializer(initializer);
                }
            }

            app.UseAntiforgery();
            app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

            app.Run();
        }
    }

    public class ActivityIdHelper
    {
        public override string ToString()
        {
            if (Trace.CorrelationManager.ActivityId == Guid.Empty)
            {
                Trace.CorrelationManager.ActivityId = Guid.NewGuid();
            }

            return Trace.CorrelationManager.ActivityId.ToString();
        }
    }

    public class WebRequestInfo
    {
        public override string ToString()
        {
            return "Request information"; // Modified as HttpContext.Current is not available in ASP.NET Core
        }
    }
}
