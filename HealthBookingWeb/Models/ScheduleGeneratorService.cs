using Microsoft.Extensions.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using HealthBookingWeb.Data;
using HealthBookingWeb.Models;

public class ScheduleGeneratorService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ScheduleGeneratorService> _logger;

    public ScheduleGeneratorService(IServiceProvider serviceProvider, ILogger<ScheduleGeneratorService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using (var scope = _serviceProvider.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<HealthBookingDbContext>();
                    var today = DateTime.Today;

                    var timeSlots = new[]
                    {
                    "08:00 - 09:00",
                    "09:00 - 10:00",
                    "10:00 - 11:00",
                    "13:00 - 14:00",
                    "14:00 - 15:00",
                    "15:00 - 16:00"
                };

                    var daysToCreate = 7;

                    var doctors = await context.DoctorProfiles.ToListAsync();

                    foreach (var doctor in doctors)
                    {
                        for (int i = 0; i < daysToCreate; i++)
                        {
                            var date = today.AddDays(i);

                            foreach (var time in timeSlots)
                            {
                                bool exists = await context.Schedules.AnyAsync(s =>
                                    s.DoctorId == doctor.DoctorProfileId &&
                                    s.Date == date && s.TimeSlot == time);

                                if (!exists)
                                {
                                    context.Schedules.Add(new Schedule
                                    {
                                        DoctorId = doctor.DoctorProfileId,
                                        Date = date,
                                        TimeSlot = time,
                                        IsBooked = false
                                    });
                                }
                            }
                        }
                    }

                    await context.SaveChangesAsync();
                    _logger.LogInformation("✅ Schedule generation completed successfully");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error occurred while generating schedules: {Message}", ex.Message);
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
                continue;
            }

            await Task.Delay(TimeSpan.FromHours(24), stoppingToken); // chạy lại sau 1 ngày
        }
    }

}
