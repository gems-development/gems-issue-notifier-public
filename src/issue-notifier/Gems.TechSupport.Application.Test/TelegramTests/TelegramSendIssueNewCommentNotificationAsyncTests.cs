using Gems.TechSupport.Application.Abstractions.Messengers;
using Gems.TechSupport.Application.Test.HelperMethods;
using Gems.TechSupport.Infrastructure.Services.Messengers.Telegram;
using Moq;
using NUnit.Framework;
using Telegram.Bot;
using Telegram.Bot.Requests;
using Telegram.Bot.Requests.Abstractions;
using Telegram.Bot.Types;
using static Gems.TechSupport.Infrastructure.Services.Messengers.MessengerMethods;
namespace Gems.TechSupport.Application.Test.TelegramTests;


[TestFixture]
public class TelegramSendIssueNewCommentNotificationAsyncTests
{
    private const int MaxMessageLength = 4096;
    private const string Ellipsis = "...";
    private const long IssueId = 1;
    private const long AssigneeId = 1;
    private const string ContactFullName = "name";

    private static readonly string[] AllowedTags =
    {
        "b", "strong", "i", "em", "u", "ins", "s", "strike", "del", "code", "pre", "a", "blockquote"
    };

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

    // ---------- Valid Configuration ----------

    [Test]
    public async Task GivenChatAndThreadConfigured_ShouldSendToThatChatAndThread()
    {
        var sut = CreateSut();

        string message = new string('*', 10);

        await SendAsync(sut, message);

        VerifyRequestCount(Times.Once());
        AssertSentTo(
            long.Parse(TelegramOptionsSetup.DefaultOptions().Methods[IssueCommentCreated].ChatId),
            TelegramOptionsSetup.DefaultOptions().Methods[IssueCommentCreated].ThreadId);
    }

    [Test]
    public async Task GivenNoThreadConfigured_ShouldSendToChatWithoutThread()
    {
        var sut = CreateSut(TelegramOptionsSetup.NullThreadIdOptions());

        string message = new string('*', 10);

        await SendAsync(sut, message);

        VerifyRequestCount(Times.Once());
        AssertSentTo(
            long.Parse(TelegramOptionsSetup.NullThreadIdOptions().Methods[IssueCommentCreated].ChatId),
            TelegramOptionsSetup.NullThreadIdOptions().Methods[IssueCommentCreated].ThreadId);
    }

    [Test]
    public async Task GivenValidConfiguration_ShouldReplaceAndSendMessage()
    {
        var sut = CreateSut();

        string message = new string('*', 10);

        await SendAsync(sut, message);

        VerifyRequestCount(Times.Once());

        Assert.That(SentMessage, Does.Contain(message));
        Assert.That(SentMessage, Does.Contain(TelegramOptionsSetup.DefaultOptions().AssigneeUsername[AssigneeId]));
        Assert.That(SentMessage, Does.Contain(IssueId.ToString()));
        Assert.That(SentMessage, Does.Contain(ContactFullName));
    }

    // ---------- Truncation ----------

    [TestCase(5, "Issue [id] from [contact]: [comment]", "Issue 1 from name: *****...",
        TestName = "CommentLongerThanLimit_IsTruncatedWithEllipsis")]
    [TestCase(20, "Issue [id] from [contact]: [comment]", "Issue 1 from name: **********",
        TestName = "CommentShorterThanLimit_IsNotTruncated")]
    public async Task GivenMaxCommentLength_ShouldTruncateCommentOnlyWhenNeeded(
        int maxCommentLength, string template, string expected)
    {
        var sut = CreateSut(TelegramOptionsSetup.DefaultOptions(
            maxCommentLength: maxCommentLength,
            issueCommentCreatedMessageTemplate: template));

        await SendAsync(sut, new string('*', 10));

        VerifyRequestCount(Times.Once());
        Assert.That(SentMessage, Is.EqualTo(expected));
    }

    [Test]
    public async Task GivenCommentExceedsMaxMessageLength_ShouldTruncateToLimit()
    {
        var sut = CreateSut();

        await SendAsync(sut, new string('*', MaxMessageLength + 100));

        VerifyRequestCount(Times.Once());
        Assert.That(SentMessage.Length, Is.LessThanOrEqualTo(MaxMessageLength));
        Assert.That(SentMessage, Does.EndWith(Ellipsis));
    }

    // ---------- Invalid configuration ----------

    [Test]
    public void GivenTemplateExceedsMaxMessageLength_ShouldThrow()
    {
        var sut = CreateSut(TelegramOptionsSetup.DefaultOptions(
            issueCommentCreatedMessageTemplate: new string('*', MaxMessageLength + 100)));

        Assert.ThrowsAsync<InvalidOperationException>(
            () =>  SendAsync(sut, new string('*', 10)));

        VerifyRequestCount(Times.Never());
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void GivenNonPositiveMaxCommentLength_ShouldThrow(int maxCommentLength)
    {
        var sut = CreateSut(TelegramOptionsSetup.DefaultOptions(
            maxCommentLength: maxCommentLength));

        Assert.ThrowsAsync<InvalidOperationException>(
            () =>  SendAsync(sut, new string('*', 10)));

        VerifyRequestCount(Times.Never());
    }

    // ---------- Tags ----------

    [TestCaseSource(nameof(AllowedTags))]
    public async Task GivenAllowedTag_ShouldKeepIt(string tag)
    {
        var sut = CreateSut();
        var comment = $"<{tag}> message content </{tag}>";

        await SendAsync(sut, comment);

        VerifyRequestCount(Times.Once());
        Assert.That(SentMessage, Does.Contain(comment));
    }

    [TestCase("br")]
    [TestCase("div")]
    [TestCase("span")]
    public async Task GivenNotAllowedTag_ShouldRemoveTagAndKeepContent(string tag)
    {
        var sut = CreateSut();

        await SendAsync(sut, $"<{tag}> message content </{tag}>");

        VerifyRequestCount(Times.Once());
        Assert.That(SentMessage, Does.Not.Contain($"<{tag}>"));
        Assert.That(SentMessage, Does.Not.Contain($"</{tag}>"));
        Assert.That(SentMessage, Does.Contain("message content"));
    }

    // ---------- Sanitizing ----------

    [TestCase("<div><div>TEXT</div></div>", "TEXT",
        TestName = "NestedDisallowedTags_AreStripped")]
    [TestCase("<div>TEXT_1 <div>TEXT_2</div></div>", "TEXT_1 TEXT_2",
        TestName = "NestedDisallowedTagsWithText_KeepsAllText")]
    [TestCase("<blockquote>TEXT_1 <blockquote>TEXT_2</blockquote></blockquote>",
        "<blockquote>TEXT_1 <blockquote>TEXT_2</blockquote></blockquote>",
        TestName = "NestedAllowedTags_AreKept")]
    [TestCase("<blockquote>TEXT_1 <div>TEXT_2</div></blockquote>",
        "<blockquote>TEXT_1 TEXT_2</blockquote>",
        TestName = "DisallowedTagInsideAllowedTag_IsStripped")]
    [TestCase("<blockquote>TEXT_1 <b>TEXT_2</b></blockquote>",
        "<blockquote>TEXT_1 <b>TEXT_2</b></blockquote>",
        TestName = "AllowedTagInsideAllowedTag_IsKept")]
    [TestCase("<div>TEXT_1 <blockquote>TEXT_2</blockquote></div>",
        "TEXT_1 <blockquote>TEXT_2</blockquote>",
        TestName = "AllowedTagInsideDisallowedTag_IsKept")]
    public async Task GivenComment_ShouldSanitizeAndKeepContent(string comment, string expected)
    {
        var sut = CreateSut(TelegramOptionsSetup.DefaultOptions(
            issueCommentCreatedMessageTemplate: "[comment]"));

        await SendAsync(sut, comment);

        VerifyRequestCount(Times.Once());
        Assert.That(SentMessage, Is.EqualTo(expected));
    }

    // ---------- Helpers ----------

    private IMessengerService CreateSut(TelegramOptions? options = null)
    {
        var monitor = TelegramOptionsSetup.CreateOptionsMonitor(
            options ?? TelegramOptionsSetup.DefaultOptions());
        return new TelegramService(_botClient.Object, monitor.Object);
    }

    private static Task SendAsync(IMessengerService sut, string comment) =>
        sut.SendIssueNewCommentNotificationAsync(
            IssueId, AssigneeId, ContactFullName, comment, CancellationToken.None);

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

