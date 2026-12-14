namespace Gems.TechSupport.Infrastructure.BackgroundJobs;

internal sealed class ProcessOutboxMessagesOptions
{
    public required int GreetingsIntervalInHours { get; init; }
    public required int DomainEventProcessIntervalInSeconds { get; init; }
    public required int CommentAggregatorProcessIntervalInSeconds { get; init; }
    public required int ProcessMessagesBatchSize { get; init; }
    public required int RetryCount { get; init; }
}
