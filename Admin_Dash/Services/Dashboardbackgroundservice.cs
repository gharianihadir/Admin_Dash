using Admin_Dash.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace Admin_Dash.Services
{
    public class DashboardBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _services;
        private readonly IHubContext<DashboardHub> _hub;
        private readonly ILogger<DashboardBackgroundService> _logger;

        public DashboardBackgroundService(
            IServiceProvider services,
            IHubContext<DashboardHub> hub,
            ILogger<DashboardBackgroundService> logger)
        {
            _services = services;
            _hub = hub;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("BackgroundService démarré — poll toutes les 2 min");

            while (!stoppingToken.IsCancellationRequested)
            {
                // Attendre 2 minutes AVANT d'exécuter
                await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken);

                try
                {
                    using var scope = _services.CreateScope();
                    var store = scope.ServiceProvider.GetRequiredService<ConnectionStore>();
                    var svc = scope.ServiceProvider.GetRequiredService<MetadataService>();

                    // Si personne n'est encore connecté, on skip
                    if (string.IsNullOrEmpty(store.ConnectionString))
                    {
                        _logger.LogWarning("ConnectionStore vide — skip refresh");
                        continue;
                    }

                    svc.SetConnection(store.ConnectionString);

                    var data = await svc.GetDashboardDataAsync(
                        store.FactTable,
                        store.Dimensions);

                    // Envoyer à TOUS les clients SignalR connectés
                    await _hub.Clients.All.SendAsync("refresh", data, stoppingToken);

                    _logger.LogInformation(
                        "Dashboard rafraîchi à {t} — {n} changements",
                        DateTime.Now.ToShortTimeString(),
                        data.TotalChangesDetected);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur lors du refresh dashboard");
                }
            }
        }
    }
}