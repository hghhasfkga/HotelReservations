using System.Configuration;
using System.Windows;
using HotelReservation.Application.DI;
using HotelReservation.Desktop.Services;
using HotelReservation.Desktop.ViewModels;
using HotelReservation.Desktop.Views;
using HotelReservation.Infrastructure.DI;
using HotelReservation.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace HotelReservation.Desktop;

public partial class App : System.Windows.Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    protected override async void OnStartup(StartupEventArgs e)
    {
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File("logs/desktop-.log", rollingInterval: RollingInterval.Day)
            .CreateLogger();

        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddApplication();
        services.AddInfrastructure(configuration);
        services.AddHotelIdentityCore();

        services.AddSingleton<DesktopSession>();
        services.AddTransient<LoginViewModel>();
        services.AddTransient<MainViewModel>();
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<ClientsViewModel>();
        services.AddTransient<RoomsViewModel>();
        services.AddTransient<ReservationsViewModel>();
        services.AddTransient<PaymentsViewModel>();
        services.AddTransient<EmployeesViewModel>();
        services.AddTransient<UsersViewModel>();
        services.AddTransient<AlertsViewModel>();

        Services = services.BuildServiceProvider();

        try
        {
            await DbInitializer.InitializeAsync(Services);
        }
        catch (Exception exception)
        {
            Log.Error(exception, "Impossible d'initialiser la base de données.");
            MessageBox.Show(
                $"Impossible de se connecter à la base de données :\n{exception.Message}",
                "Hôtel Reservation",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown();
            return;
        }

        ShowLogin();
        ShutdownMode = ShutdownMode.OnMainWindowClose;

        base.OnStartup(e);
    }

    public static void ShowLogin()
    {
        var loginViewModel = Services.GetRequiredService<LoginViewModel>();
        var loginView = new LoginView { DataContext = loginViewModel };
        loginViewModel.LoginSucceeded += (_, _) =>
        {
            var mainWindow = new MainWindow { DataContext = Services.GetRequiredService<MainViewModel>() };
            Current.MainWindow = mainWindow;
            mainWindow.Show();
            loginView.Close();
        };

        Current.MainWindow = loginView;
        loginView.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Log.CloseAndFlush();
        base.OnExit(e);
    }
}
