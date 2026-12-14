using Gems.TechSupport.Application;
using Gems.TechSupport.Application.Abstractions.Okdesk;
using Gems.TechSupport.Application.Abstractions.Messengers;
using Gems.TechSupport.Infrastructure.BackgroundJobs;
using Gems.TechSupport.Infrastructure.Metrics;
using Gems.TechSupport.Infrastructure.Services.Okdesk;
using Gems.TechSupport.Infrastructure.Services.Messengers.Telegram;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using Polly;
using Quartz;
using System.Threading.RateLimiting;
using Gems.TechSupport.Application.Abstractions.Aggregation;
using Gems.TechSupport.Infrastructure.Services.Aggregation;
using Gems.TechSupport.Infrastructure.Services.Okdesk.Decorators;
using System.Diagnostics.Metrics;
using Fluxer.Net;
using Gems.TechSupport.Application.Options;
using Gems.TechSupport.Infrastructure.Services.Messengers.Fluxer;
using Telegram.Bot;
using Microsoft.FeatureManagement;
using Gems.TechSupport.Infrastructure.Services.Messengers;


namespace Gems.TechSupport.Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddOkdeskHttpClient(configuration)
            .AddQuartzBackgroudJobs(configuration);

        if (IsMessengerNotificationEnabled(configuration).GetAwaiter().GetResult())
        {
            services.AddMessengers(configuration);
            services.AddScoped<IMessengerService>(sp =>
                ActivatorUtilities.CreateInstance<MessengerService>(
                    sp, sp.GetKeyedServices<IMessengerService>(KeyedService.AnyKey)));

        }
        else services.AddScoped<IMessengerService, DummyMessengerService>();

        services.AddSingleton<IDisplayNameService, DisplayNameService>();
        services.Configure<ProblemTemplatesOptions>(
            configuration
                .GetSection(OkdeskOptions.ConfigurationSection)
                .GetSection(ProblemTemplatesOptions.ConfigurationSection));

        return services;
    }

    public static IServiceCollection AddRecordMetrics(this IServiceCollection services)
    {
        services.AddSingleton<ProcessedDomainEventsMetrics>(sp =>
        {
            var meterFactory = sp.GetRequiredService<IMeterFactory>();
            return new ProcessedDomainEventsMetrics(meterFactory);
        });
        services.AddSingleton<ProcessedPostCommentsMetrics>(sp =>
        {
            var meterFactory = sp.GetRequiredService<IMeterFactory>();
            return new ProcessedPostCommentsMetrics(meterFactory);
        });
        return services;
    }

    private static IServiceCollection AddOkdeskHttpClient(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<OkdeskOptions>(configuration.GetSection(ApplicationConstants.ConfigurationSections.Okdesk));

        services.AddHttpClient<IOkdeskService, OkdeskService>((serviceProvider, options) =>
        {
            var okdeskSettings = serviceProvider.GetRequiredService<IOptionsMonitor<OkdeskOptions>>().CurrentValue;

            options.BaseAddress = new Uri(okdeskSettings.BaseAddress);
        }).AddResilienceHandler("okdesk-resilience-pipeline", (pipeline, context) =>
        {
            var okdeskSettings = context.ServiceProvider.GetRequiredService<IOptionsMonitor<OkdeskOptions>>().CurrentValue;

            pipeline.AddRateLimiter(new TokenBucketRateLimiter(new TokenBucketRateLimiterOptions
            {
                TokenLimit = okdeskSettings.RequestsPerSecondLimit,
                TokensPerPeriod = okdeskSettings.RequestsPerSecondLimit,
                ReplenishmentPeriod = TimeSpan.FromSeconds(okdeskSettings.RequestsPerSecondLimit),
                QueueLimit = int.MaxValue,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            }));

            pipeline.AddRetry(new HttpRetryStrategyOptions
            {
                MaxRetryAttempts = 3,
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true,
                Delay = TimeSpan.FromSeconds(1)
            });
        });

        services.Decorate<IOkdeskService, OkdeskServiceWithMetrics>();
        services.AddSingleton<RateLimitedOkdeskService>();
        services.Decorate<IOkdeskService, RateLimitedOkdeskService>();

        services.AddScoped<IOkdeskNotificationTemplatesProvider, OkdeskNotificationTemplatesProvider>();

        services.AddScoped<IProcessedObserver, ProcessedObserver>();

        services.AddScoped<IIssueCommentAggregatePlanBuilder, IssueCommentAggregatePlanBuilder>();

        services.AddScoped<ICommentComposer, CommentComposer>();



        return services;
    }

    private static IServiceCollection AddTelegramBotClient(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<TelegramOptions>(configuration.GetSection(ApplicationConstants.ConfigurationSections.Telegram));

        services.AddSingleton<ITelegramBotClient>(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<IOptionsMonitor<TelegramOptions>>().CurrentValue;
            TelegramBotClient client;
            try
            {
                client = new TelegramBotClient(options.BotToken);
            }
            catch (ArgumentException e)
            {
                throw new ArgumentException(e.Message);
            }

            return client;
        });

        services.AddKeyedScoped<IMessengerService, TelegramService>(Constants.MessengerNames.Telegram);

        return services;
    }

    private static IServiceCollection AddFluxerBotClient(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<FluxerOptions>(configuration.GetSection(ApplicationConstants.ConfigurationSections.Fluxer));

        services.AddSingleton<FluxerClient>(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<IOptionsMonitor<FluxerOptions>>().CurrentValue;
            FluxerClient client;

            try
            {
                var fluxerConfig = new FluxerConfig
                {
                    ApiBaseUrl = options.ApiLink,
                    GatewayUrl = options.GatewayLink
                };
                client = new FluxerClient(options.BotToken, fluxerConfig);
            }
            catch (ArgumentException e)
            {
                throw new ArgumentException(e.Message);
            }

            return client;
        });

        services.AddScoped<IFluxerClientProvider, FluxerClientProvider>();

        services.AddKeyedScoped<IMessengerService, FluxerService>(Constants.MessengerNames.Fluxer);

        return services;
    }

    private static IServiceCollection AddMessengers(this IServiceCollection services, IConfiguration configuration)
    {
        var messengersConfiguration = 
            configuration.GetSection(ApplicationConstants.ConfigurationSections.Messengers).GetChildren().ToList();
        
        Dictionary<string, Func<IServiceCollection, IConfiguration, IServiceCollection>> messengerBotClients = new()
        {
            [Constants.MessengerNames.Telegram] = AddTelegramBotClient,
            [Constants.MessengerNames.Fluxer] = AddFluxerBotClient
        };

        var disabledMessengersCount = 0;
       

        foreach (var messenger in messengersConfiguration)
        {
            if (messenger.GetValue<bool>("Enabled"))
            {
                messengerBotClients[messenger.Key](services, configuration);
            }
            else
            {
                disabledMessengersCount += 1;
            }
        }

        if (disabledMessengersCount == messengersConfiguration.Count)
        {
            throw new InvalidOperationException("Configuration error: both messengers are disabled");
        }

        return services;
    }

    private static IServiceCollection AddQuartzBackgroudJobs(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ProcessOutboxMessagesOptions>(
            configuration.GetSection(ApplicationConstants.ConfigurationSections.OutboxMessages));

        services.Configure<StaleIssueNotificationOptions>(
            configuration.GetSection(ApplicationConstants.ConfigurationSections.StaleIssueNotification));

        services.Configure<ReminderOptions>(
            configuration.GetSection(ApplicationConstants.ConfigurationSections.Reminder));

        services.AddQuartz();
        services.AddQuartzHostedService(options =>
        {
            options.WaitForJobsToComplete = true;
            options.AwaitApplicationStarted = true;
        });

        services.ConfigureOptions<BackgroundJobsSetup>();

        return services;
    }

    private static Task<bool> IsMessengerNotificationEnabled(IConfiguration configuration)
    {
        var featureManager = new FeatureManager(new ConfigurationFeatureDefinitionProvider(configuration));

        return featureManager.IsEnabledAsync(Constants.MessengerFeatures.NotificationViaMessenger);
    }
}
