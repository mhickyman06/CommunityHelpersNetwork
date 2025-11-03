using System;
using HelpersNetwork.Data;
using HelpersNetwork.Logging;
using HelpersNetwork.Models;
using HelpersNetwork.Models.SeedRoles;
using HelpersNetwork.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NLog.Extensions.Logging;
using StudentProject.Models.SeedRoles;
using DotNetEnv;

namespace HelpersNetwork
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            Env.Load();
            
            // Configure logging
            builder.Logging.AddConfiguration(builder.Configuration.GetSection("Logging"));
            builder.Logging.AddDebug();
            builder.Logging.AddConsole();
            builder.Logging.AddEventLog();
            builder.Logging.AddNLog();


            var dbName = Environment.GetEnvironmentVariable("DB_NAME");
            var dbUser = Environment.GetEnvironmentVariable("DB_USER");
            var dbPassword = Environment.GetEnvironmentVariable("DB_PASSWORD");

            var connectionString = $"Server=db,1433;Database={dbName};User Id={dbUser};Password={dbPassword};TrustServerCertificate=True;";


            // Configure services
            builder.Services.AddDbContext<HelpersNetworkIdentityDbContext>(options =>
                options.UseSqlServer(builder.Configuration.GetConnectionString(connectionString) ?? throw new InvalidOperationException("Connection string not found")));

            builder.Services.AddTransient<IHelpersNetworkRepository<NewsModel>, HelpersNetworkRepository<NewsModel>>();
            builder.Services.AddTransient<IHelpersNetworkRepository<ProjectGallery>, HelpersNetworkRepository<ProjectGallery>>();
            builder.Services.AddTransient<IHelpersNetworkRepository<DailyViewModel>, HelpersNetworkRepository<DailyViewModel>>();
            builder.Services.AddTransient<IHelpersNetworkRepository<CommunityLatestProject>, HelpersNetworkRepository<CommunityLatestProject>>();
            builder.Services.AddTransient<IHelpersNetworkRepository<HelpersNetworkBranchesTb>, HelpersNetworkRepository<HelpersNetworkBranchesTb>>();
            builder.Services.AddTransient<IHelpersNetworkRepository<chnbankdetails>, HelpersNetworkRepository<chnbankdetails>>();
            builder.Services.AddTransient<IFileManagerService, FileManagerService>();
            builder.Services.AddTransient<Services.IMailService, Services.MailService>();
            builder.Services.AddSingleton<ILog, LogNLog>();
            builder.Services.AddTransient<RolesSeeder>();
            builder.Services.AddHostedService<SetupIdentityDataSeeder>();
            builder.Services.Configure<MailSettings>(builder.Configuration.GetSection("MailSettings"));

            builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.SignIn.RequireConfirmedAccount = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequiredUniqueChars = 0;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireDigit = false;
                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedEmail = true;
            })
            .AddDefaultTokenProviders()
            .AddEntityFrameworkStores<HelpersNetworkIdentityDbContext>();

            builder.Services.Configure<DataProtectionTokenProviderOptions>(opt =>
                opt.TokenLifespan = TimeSpan.FromMinutes(10));

            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = "/api/Account/Login";
                options.AccessDeniedPath = "/api/Account/AccessDenied";
                options.Cookie.IsEssential = true;
            });

            builder.Services.Configure<FormOptions>(options =>
            {
                options.ValueLengthLimit = int.MaxValue;
                options.MultipartBodyLengthLimit = int.MaxValue;
                options.MemoryBufferThreshold = int.MaxValue;
            });

            builder.Services.AddControllersWithViews();
            builder.Services.AddRazorPages();
            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy("AdminPanel", policy => policy.RequireRole("Admin"));
            });

            var app = builder.Build();

            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<HelpersNetworkIdentityDbContext>();
                db.Database.Migrate();   // ✅ auto create tables
            }


            // Configure pipeline
            if (app.Environment.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Error");
                app.UseStatusCodePagesWithRedirects("/Error/{0}");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();
            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.Run();
        }
    }
}
