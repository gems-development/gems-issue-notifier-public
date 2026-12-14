namespace Gems.TechSupport.Infrastructure.BackgroundJobs;
internal sealed class FireStatusNotificationOptions
{
    public int SilenceThresholdInHours { get; init; } = 4;
    public int RepeatIntervalInHours { get; init; } = 4;
    public int CheckIntervalInMinutes { get; init; } = 5;

}
