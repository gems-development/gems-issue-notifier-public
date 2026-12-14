using Gems.TechSupport.Application.Abstractions.Messengers;
using Gems.TechSupport.Infrastructure.Services.Messengers.Fluxer;
using static Gems.TechSupport.Infrastructure.Services.Messengers.MessengerMethods;
using Moq;
using NUnit.Framework;

namespace Gems.TechSupport.Application.Test.FluxerTests;

[TestFixture]
public class FluxerSendStaleNotificationAsyncTests
{
    private const long IssueId = 1;
    private const long AssigneeId = 1;
    private const string AsigneeFullName = "name";
    private const int Hours = 100;

    private Mock<IFluxerClientProvider> _fluxerClientProvider = null!;
    private ulong? _sentChannelId;
    private string? _sentMessage;

    private ulong SentChannelId
    {
        get
        {
            Assert.That(_sentChannelId, Is.Not.Null, "No message was sent.");
            return _sentChannelId!.Value;
        }
    }

    private string SentMessage
    {
        get
        {
            Assert.That(_sentMessage, Is.Not.Null, "No message was sent.");
            return _sentMessage!;
        }
    }

    [SetUp]
    public void SetUp()
    {
        _sentChannelId = null;
        _sentMessage = null;

        _fluxerClientProvider = new Mock<IFluxerClientProvider>();
        _fluxerClientProvider
            .Setup(x => x.SendMessageAsync(It.IsAny<ulong>(), It.IsAny<string>()))
            .Callback<ulong, string>((channelId, content) =>
            {
                _sentChannelId = channelId;
                _sentMessage = content;
            });
    }
    // ---------- Valid configuration ----------


    [Test]
    public async Task GivenChannelConfigured_ShouldSendToThatChannel()
    {
        var sut = CreateSut();

        await SendAsync(sut, Hours);

        VerifyRequestCount(Times.Once());

        Assert.That(SentChannelId, Is.EqualTo(FluxerOptionsSetup.DefaultOptions().Methods[StaleIssueNotification].ChannelId));
    }

    [Test]

    public async Task GivenValidConfiguration_ShouldReplaceAndSendMessage()
    {
        var sut = CreateSut();

        await SendAsync(sut, Hours);

        VerifyRequestCount(Times.Once());

        Assert.That(SentMessage, Does.Contain(FluxerOptionsSetup.DefaultOptions().AssigneeUsername[AssigneeId]));
        Assert.That(SentMessage, Does.Contain(AsigneeFullName));
        Assert.That(SentMessage, Does.Contain(Hours.ToString()));
        Assert.That(SentMessage, Does.Contain(IssueId.ToString()));
    }

    // ---------- Helpers ----------

    private IMessengerService CreateSut(FluxerOptions? options = null)
    {
        var monitor = FluxerOptionsSetup.CreateOptionsMonitor(
            options ?? FluxerOptionsSetup.DefaultOptions());
        return new FluxerService(_fluxerClientProvider.Object, monitor.Object);
    }

    private static Task SendAsync(IMessengerService sut, int hours) =>
        sut.SendStaleIssueNotificationAsync(
            IssueId, AssigneeId, AsigneeFullName, hours, CancellationToken.None);

    private void VerifyRequestCount(Times times) =>
        _fluxerClientProvider.Verify(
            x => x.SendMessageAsync(It.IsAny<ulong>(), It.IsAny<string>()),
            times);
}