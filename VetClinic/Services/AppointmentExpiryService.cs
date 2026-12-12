namespace VetClinic.Services
{
    // Runs in the background while the app is running. Every few minutes it marks
    // pending requests whose time has already passed as Expired, so an old request
    // never stays "Pending" forever.
    public class AppointmentExpiryService(IServiceScopeFactory scopes, ILogger<AppointmentExpiryService> logger)
        : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // The first run happens at start-up, then once every Interval.
            using var timer = new PeriodicTimer(Interval);
            do
            {
                try
                {
                    // The service is a singleton, but the database context is scoped,
                    // so each run gets its own scope.
                    using var scope = scopes.CreateScope();
                    var appointments = scope.ServiceProvider.GetRequiredService<IAppointmentService>();
                    var count = await appointments.ExpireOldRequestsAsync();
                    if (count > 0)
                        logger.LogInformation("{Count} old pending appointment(s) marked as Expired.", count);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // A database hiccup should not stop the app; try again next time.
                    logger.LogWarning(ex, "Could not expire old pending appointments.");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}
