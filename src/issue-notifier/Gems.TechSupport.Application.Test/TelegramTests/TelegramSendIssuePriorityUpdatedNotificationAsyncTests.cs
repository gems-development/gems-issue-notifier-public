using Gems.TechSupport.Application.Abstractions.Messengers;
using Gems.TechSupport.Application.Test.HelperMethods;
using Gems.TechSupport.Domain.Enums;
using Gems.TechSupport.Infrastructure.Services.Messengers.Telegram;
using Moq;
using NUnit.Framework;
using Telegram.Bot;
using Telegram.Bot.Requests;
using Telegram.Bot.Requests.Abstractions;
using static Gems.TechSupport.Infrastructure.Services.Messengers.MessengerMethods;
using Telegram.Bot.Types;

namespace Gems.TechSupport.Application.Test.TelegramTests;

[TestFixture]
public class TelegramSendIssuePriorityUpdatedNotificationAsyncTests
{
    private const long IssueId = 1;
    private const long AssigneeId = 1;
    private const string ContactFullName = "name";

    private Mock<ITelegramBotClient> _botClient = null!;
    private SendMessageRequest? _sentRequest;

    private SendMessageRequest SentRequest
    {
        get
        {
            Assert.That(_sentRequest, Is.Not.Null, "No message was sent.");
            return _sentRequest!;
        }
    }

    private string SentMessage => SentRequest.Text;

    [SetUp]
    public void SetUp()
    {
        _sentRequest = null;

        _botClient = new Mock<ITelegramBotClient>();
        _botClient
            .Setup(x => x.SendRequest<Message>(
                It.IsAny<IRequest<Message>>(),
                It.IsAny<CancellationToken>()))
            .Callback<IRequest<Message>, CancellationToken>((request, _) =>
            {
                if (request is SendMessageRequest sendMessageRequest)
                {
                    _sentRequest = sendMessageRequest;
                }
            })
            .ReturnsAsync(new Message());
    }
    // ---------- Valid configuration ----------

    [Test]
    public async Task GivenChatAndThreadConfigured_ShouldSendToThatChatAndThread()
    {
        var sut = CreateSut();

        await SendAsync(sut, IssuePriority.Low);

        VerifyRequestCount(Times.Once());
        AssertSentTo(
            long.Parse(TelegramOptionsSetup.DefaultOptions().Methods[IssuePriorityUpdated].ChatId),
            TelegramOptionsSetup.DefaultOptions().Methods[IssuePriorityUpdated].ThreadId);
    }

    [Test]
    public async Task GivenNoThreadConfigured_ShouldSendToChatWithoutThread()
    {
        var sut = CreateSut(TelegramOptionsSetup.NullThreadIdOptions());

        await SendAsync(sut, IssuePriority.Low);

        VerifyRequestCount(Times.Once());
        AssertSentTo(
            long.Parse(TelegramOptionsSetup.NullThreadIdOptions().Methods[IssuePriorityUpdated].ChatId),
            TelegramOptionsSetup.NullThreadIdOptions().Methods[IssuePriorityUpdated].ThreadId);
    }

    [Test]
    public async Task GivenValidConfiguration_ShouldReplaceAndSendMessage()
    {
        var sut = CreateSut();

        await SendAsync(sut, IssuePriority.Low);

        VerifyRequestCount(Times.Once());

        Assert.That(SentMessage, Does.Contain(TelegramOptionsSetup.DefaultOptions().AssigneeUsername[AssigneeId]));
        Assert.That(SentMessage, Does.Contain(IssueId.ToString()));
        Assert.That(SentMessage, Does.Contain(ContactFullName));
    }

    [TestCase(IssuePriority.Low, "Низкий")]
    public async Task GivenPriority_ShouldTranslateAndSendMessage(IssuePriority priority, string translatedPriority)
    {
        var sut = CreateSut();

        await SendAsync(sut, priority);

        VerifyRequestCount(Times.Once());
        Assert.That(SentMessage, Does.Contain(translatedPriority));
    }

    // ---------- Helpers ----------

    private IMessengerService CreateSut(TelegramOptions? options = null)
    {
        var monitor = TelegramOptionsSetup.CreateOptionsMonitor(
            options ?? TelegramOptionsSetup.DefaultOptions());
        return new TelegramService(_botClient.Object, monitor.Object);
    }

    private static Task SendAsync(IMessengerService sut, IssuePriority priority) =>
        sut.SendIssuePriorityUpdatedNotificationAsync(
            IssueId, AssigneeId, ContactFullName, priority, CancellationToken.None);

    private void VerifyRequestCount(Times times) =>
        _botClient.Verify(
            x => x.SendRequest<Message>(
                It.IsAny<IRequest<Message>>(),
                It.IsAny<CancellationToken>()),
            times);
    private void AssertSentTo(long expectedChatId, int? expectedThreadId)
    {
        Assert.Multiple(() =>
        {
            Assert.That(SentRequest.ChatId.Identifier, Is.EqualTo(expectedChatId), "Wrong chat.");
            Assert.That(SentRequest.MessageThreadId, Is.EqualTo(expectedThreadId), "Wrong thread.");
        });
    }
}