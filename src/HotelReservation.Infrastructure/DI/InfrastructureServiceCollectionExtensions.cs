using HotelReservation.Application.Interfaces;
using HotelReservation.Domain.Entities;
using HotelReservation.Infrastructure.Persistence;
using HotelReservation.Infrastructure.Repositories;
using HotelReservation.Infrastructure.Services;
using HotelReservation.Infrastructure.Settings;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;

namespace HotelReservation.Infrastructure.DI;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? @"Server=.\SQLEXPRESS;Database=HotelReservation;Trusted_Connection=True;TrustServerCertificate=True;";

        services.AddDbContext<AppDbContext>(options => options
            .UseSqlServer(connectionString, sql => sql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));

        services.Configure<EmailSettings>(configuration.GetSection("Email"));
        services.PostConfigure<EmailSettings>(settings =>
        {
            settings.SmtpHost = Environment.GetEnvironmentVariable("HOTEL_SMTP_HOST") ?? settings.SmtpHost;
            if (int.TryParse(Environment.GetEnvironmentVariable("HOTEL_SMTP_PORT"), out var port))
            {
                settings.SmtpPort = port;
            }

            if (bool.TryParse(Environment.GetEnvironmentVariable("HOTEL_SMTP_SSL"), out var ssl))
            {
                settings.EnableSsl = ssl;
            }

            settings.User = Environment.GetEnvironmentVariable("HOTEL_SMTP_USER") ?? settings.User;
            settings.Password = Environment.GetEnvironmentVariable("HOTEL_SMTP_PASSWORD") ?? settings.Password;
            settings.FromAddress = Environment.GetEnvironmentVariable("HOTEL_SMTP_FROM") ?? settings.FromAddress;
            settings.FromName = Environment.GetEnvironmentVariable("HOTEL_SMTP_FROM_NAME") ?? settings.FromName;
        });
        services.AddScoped<IEmailService, EmailService>();
        services.AddSingleton<IQrCodeService, QrCodeService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IDataExchangeService, DataExchangeService>();

        services.AddLogging(logging => logging.AddSerilog());

        return services;
    }

    /// <summary>
    /// Inscrit UserManager, RoleManager et les stores EF Core sans dépendre du pipeline web ASP.NET Core.
    /// </summary>
    public static IdentityBuilder AddHotelIdentityCore(this IServiceCollection services)
    {
        var builder = services.AddIdentityCore<ApplicationUser>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 6;
            options.Password.RequireDigit = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireLowercase = false;
            options.Password.RequireNonAlphanumeric = false;
        });

        builder.AddRoles<IdentityRole<int>>()
            .AddEntityFrameworkStores<AppDbContext>();

        return builder;
    }
}
