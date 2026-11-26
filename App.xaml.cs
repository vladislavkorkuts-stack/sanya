using System.IO;
using System.Windows;
using GomselmashWarranty.Business;
using GomselmashWarranty.DataAccess;
using GomselmashWarranty.DataAccess.Data;
using GomselmashWarranty.WPF.Services;
using GomselmashWarranty.WPF.ViewModels;
using GomselmashWarranty.WPF.Views;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;

namespace GomselmashWarranty.WPF;

/// <summary>
/// Главный класс приложения.
/// </summary>
public partial class App : Application
{
    private IHost? _host;

    public static IServiceProvider Services { get; private set; } = null!;

    public App()
    {
        var logDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");
        Directory.CreateDirectory(logDir);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File(
                Path.Combine(logDir, "app.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 14,
                encoding: System.Text.Encoding.UTF8,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}")
            .CreateLogger();
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            _host = Host.CreateDefaultBuilder()
                .UseSerilog()
                .ConfigureServices((_, services) =>
                {
                    services.AddDataAccess();
                    services.AddBusinessServices();

                    // Сервисы UI
                    services.AddSingleton<IDialogService, DialogService>();

                    // Окна
                    services.AddTransient<LoginWindow>();
                    services.AddTransient<MainWindow>();

                    // ViewModels
                    services.AddTransient<LoginViewModel>();
                    services.AddSingleton<MainViewModel>();
                    services.AddTransient<DashboardViewModel>();
                    services.AddTransient<RequestsViewModel>();
                    services.AddTransient<RequestEditViewModel>();
                    services.AddTransient<CompaniesViewModel>();
                    services.AddTransient<FarmsViewModel>();
                    services.AddTransient<DetailsViewModel>();
                    services.AddTransient<RIOEmployeesViewModel>();
                    services.AddTransient<UsersViewModel>();
                    services.AddTransient<ReportsViewModel>();
                    services.AddTransient<SettingsViewModel>();
                })
                .Build();

            Services = _host.Services;
            await _host.StartAsync();

            // Миграция и сидирование БД
            using (var scope = Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var logger = scope.ServiceProvider.GetRequiredService<ILogger<App>>();
                await DatabaseSeeder.SeedAsync(context, logger);
            }

            // Запуск окна авторизации
            var loginWindow = Services.GetRequiredService<LoginWindow>();
            var loginResult = loginWindow.ShowDialog();

            if (loginResult == true)
            {
                var mainWindow = Services.GetRequiredService<MainWindow>();
                MainWindow = mainWindow;
                mainWindow.Show();
            }
            else
            {
                Shutdown();
            }
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Критическая ошибка при запуске приложения.");
            MessageBox.Show(
                $"Критическая ошибка при запуске приложения:\n{ex.Message}\n\nПодробности записаны в logs/app.log.",
                "Ошибка запуска",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(-1);
        }
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        try
        {
            if (_host != null)
            {
                await _host.StopAsync(TimeSpan.FromSeconds(5));
                _host.Dispose();
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Ошибка при завершении приложения.");
        }
        finally
        {
            Log.CloseAndFlush();
            base.OnExit(e);
        }
    }
}
