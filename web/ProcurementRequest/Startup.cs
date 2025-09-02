using CommScope.AppHelper;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Identity.Web;
using Microsoft.Identity.Web.UI;
using Syncfusion.Blazor;
using Microsoft.ApplicationInsights;
using System;
using Azure.Identity;
using Microsoft.Extensions.Configuration.AzureAppConfiguration;
using Microsoft.AspNetCore.Http;

namespace ProcurementRequest
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
            string appConfigConnectionString = configuration.GetConnectionString("AppConfig");
            string appConfigPrefix = SettingsConfigHelper.AppSetting("AppConfigPrefix");
            string sharedConfigPrefix = SettingsConfigHelper.AppSetting("SharedConfigPrefix");

            var azureConfig = new ConfigurationBuilder();
            azureConfig.AddAzureAppConfiguration(options =>
            {
                options.Connect(appConfigConnectionString)
               .ConfigureKeyVault(kv =>
               {
                   kv.SetCredential(new DefaultAzureCredential());
               })
               .Select(KeyFilter.Any, appConfigPrefix)
               .Select(KeyFilter.Any, sharedConfigPrefix)
               .ConfigureRefresh(refreshOptions => refreshOptions.Register(appConfigPrefix + ":Sentinel", appConfigPrefix, refreshAll: true));
               
            }).Build(); 

            configuration = new ConfigurationBuilder()
            .AddConfiguration(configuration) // existing configuration
            .AddConfiguration(azureConfig.Build()) // Azure App Configuration
            .Build();

            ProcurementRequest.Common.Helpers.GlobalConfiguration.Initialize(configuration);

            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        // This method gets called by the runtime. Use this method to add services to the container.
        // For more information on how to configure your application, visit https://go.microsoft.com/fwlink/?LinkID=398940
        public void ConfigureServices(IServiceCollection services)
        {
            string appConfigPrefix = Configuration["AppConfigPrefix"];
            services.AddAuthentication(OpenIdConnectDefaults.AuthenticationScheme).AddMicrosoftIdentityWebApp(Configuration.GetSection(appConfigPrefix + ":AzureAd"));
            services.AddControllersWithViews().AddMicrosoftIdentityUI();

            services.AddAuthorization(options =>
            {
                // By default, all incoming requests will be authorized according to the default policy
                options.FallbackPolicy = options.DefaultPolicy;
            });

            services.AddRazorPages();
            services.AddServerSideBlazor().AddMicrosoftIdentityConsentHandler().AddCircuitOptions(options => { options.DetailedErrors = true; });
            services.AddSyncfusionBlazor();
            services.AddApplicationInsightsTelemetry();

        

        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            string appConfigPrefix = Configuration["AppConfigPrefix"];
            string key = Configuration.GetSection(appConfigPrefix + ":SyncfusionLicenseKey").Value.ToString();
            Syncfusion.Licensing.SyncfusionLicenseProvider.RegisterLicense(key);

            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }
          
            app.UseHttpsRedirection();
            app.UseStaticFiles();
            app.UseRouting();

            // Add security headers middleware
            app.Use(async (context, next) =>
            {
                // Skip security headers for Blazor Hub connections and SignalR
                if (context.Request.Path.StartsWithSegments("/_blazor") || 
                    context.Request.Path.StartsWithSegments("/_framework") ||
                    context.Request.Path.StartsWithSegments("/_vs") ||
                    context.WebSockets.IsWebSocketRequest)
                {
                    await next();
                    return;
                }

                // Security Headers
                context.Response.Headers.Add("X-Content-Type-Options", "nosniff");
                context.Response.Headers.Add("X-Frame-Options", "DENY");
                context.Response.Headers.Add("X-XSS-Protection", "1; mode=block");
                context.Response.Headers.Add("Referrer-Policy", "strict-origin-when-cross-origin");
                context.Response.Headers.Add("Permissions-Policy", "camera=(), geolocation=(), microphone=()");
                
                // Existing CSP header
                var csp = "default-src 'self'; ";

                // Script sources - Simplified for Blazor Server
                csp += "script-src 'self' 'unsafe-inline' 'unsafe-eval' ";
                csp += "https://*.syncfusion.com https://*.microsoft.com https://*.microsoftonline.com ";
                csp += "https://code.jquery.com https://maxcdn.bootstrapcdn.com https://www.clarity.ms ";
                csp += "https://h.clarity.ms; ";

                // Style sources
                csp += "style-src 'self' 'unsafe-inline' ";
                csp += "https://*.syncfusion.com https://maxcdn.bootstrapcdn.com ";
                csp += "https://fonts.googleapis.com https://use.typekit.net https://p.typekit.net; ";

                // Image sources
                csp += "img-src 'self' data: https: http:; ";

                // Font sources
                csp += "font-src 'self' data: https: http: https://p.typekit.net; ";

                // Connect sources - Very permissive for Blazor Server
                csp += "connect-src 'self' wss: ws: https: http: *; ";

                // Frame settings
                csp += "frame-src 'self'; ";
                csp += "frame-ancestors 'none'; ";

                context.Response.Headers.Add("Content-Security-Policy", csp);
                
                await next();
            });

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
                endpoints.MapBlazorHub();
                endpoints.MapFallbackToPage("/_Host");
            });

           
        }
    }
}
