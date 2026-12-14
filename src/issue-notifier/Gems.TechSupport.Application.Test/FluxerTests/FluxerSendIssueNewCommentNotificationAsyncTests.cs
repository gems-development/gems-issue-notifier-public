using Gems.TechSupport.Application.Abstractions.Messengers;
using Gems.TechSupport.Infrastructure.Services.Messengers.Fluxer;
using Moq;
using NUnit.Framework;
using static Gems.TechSupport.Infrastructure.Services.Messengers.MessengerMethods;


namespace Gems.TechSupport.Application.Test.FluxerTests;

[TestFixture]
public class FluxerSendIssueNewCommentNotificationAsyncTests
{
    private const int MaxMessageLength = 4096;
    private const string Ellipsis = "...";
    private const long IssueId = 1;
    private const long AssigneeId = 1;
    private const string ContactFullName = "name";
    private const string CommentOnlyTemplate = "[comment]";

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

        string message = new string('a', 10);

        await SendAsync(sut, message);

        VerifyRequestCount(Times.Once());

        Assert.That(SentChannelId, Is.EqualTo(FluxerOptionsSetup.DefaultOptions().Methods[IssueCommentCreated].ChannelId));
    }

    [Test]

    public async Task GivenValidConfiguration_ShouldReplaceAndSendMessage()
    {
        var sut = CreateSut();

        string message = new string('a', 10);

        await SendAsync(sut, message);

        VerifyRequestCount(Times.Once());

        Assert.That(SentMessage, Does.Contain(message));
        Assert.That(SentMessage, Does.Contain(FluxerOptionsSetup.DefaultOptions().AssigneeUsername[AssigneeId]));
        Assert.That(SentMessage, Does.Contain(IssueId.ToString()));
        Assert.That(SentMessage, Does.Contain(ContactFullName));
    }

    // ---------- Truncation ----------

    [TestCase(5, "Issue [id] from [contact]: [comment]", "Issue 1 from name: aaaaa...",
        TestName = "CommentLongerThanLimit_IsTruncatedWithEllipsis")]
    [TestCase(20, "Issue [id] from [contact]: [comment]", "Issue 1 from name: aaaaaaaaaa",
        TestName = "CommentShorterThanLimit_IsNotTruncated")]
    public async Task GivenMaxCommentLength_ShouldTruncateCommentOnlyWhenNeeded(
        int maxCommentLength, string template, string expected)
    {
        var sut = CreateSut(FluxerOptionsSetup.DefaultOptions(
            maxCommentLength: maxCommentLength,
            issueCommentCreatedMessageTemplate: template));

        await SendAsync(sut, new string('a', 10));

        VerifyRequestCount(Times.Once());
        Assert.That(SentMessage, Is.EqualTo(expected));
    }

    [Test]
    public async Task GivenCommentExceedsMaxMessageLength_ShouldTruncateToLimit()
    {
        var sut = CreateSut();

        await SendAsync(sut, new string('a', MaxMessageLength + 100));

        VerifyRequestCount(Times.Once());
        Assert.That(SentMessage.Length, Is.LessThanOrEqualTo(MaxMessageLength));
        Assert.That(SentMessage, Does.EndWith(Ellipsis));
    }

    // ---------- Invalid configuration ----------

    [Test]
    public void GivenTemplateExceedsMaxMessageLength_ShouldThrow()
    {
        var sut = CreateSut(FluxerOptionsSetup.DefaultOptions(
            issueCommentCreatedMessageTemplate: new string('a', MaxMessageLength + 100)));

        Assert.ThrowsAsync<InvalidOperationException>(
            () => SendAsync(sut, new string('a', 10)));

        VerifyRequestCount(Times.Never());
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void GivenNonPositiveMaxCommentLength_ShouldThrow(int maxCommentLength)
    {
        var sut = CreateSut(FluxerOptionsSetup.DefaultOptions(
            maxCommentLength: maxCommentLength));

        Assert.ThrowsAsync<InvalidOperationException>(
            () => SendAsync(sut, new string('a', 10)));

        VerifyRequestCount(Times.Never());
    }

    // ---------- Tag conversion ----------

    [TestCase("b", "**")]
    [TestCase("strong", "**")]
    [TestCase("i", "*")]
    [TestCase("em", "*")]
    [TestCase("u", "__")]
    [TestCase("ins", "__")]
    [TestCase("s", "~~")]
    [TestCase("strike", "~~")]
    [TestCase("del", "~~")]
    [TestCase("code", "`")]
    public async Task GivenAllowedInlineTag_ShouldConvertToMarkdown(string tag, string marker)
    {
        var sut = CreateSut(FluxerOptionsSetup.DefaultOptions(
            issueCommentCreatedMessageTemplate: CommentOnlyTemplate));

        await SendAsync(sut, $"<{tag}>message content</{tag}>");

        VerifyRequestCount(Times.Once());
        Assert.That(SentMessage, Is.EqualTo($"{marker}message content{marker}"));
    }

    [TestCase("<pre>message content</pre>", "```", "<pre>",
        TestName = "PreTag_BecomesCodeBlock")]
    [TestCase("<blockquote>message content</blockquote>", "> message content", "<blockquote>",
        TestName = "BlockquoteTag_BecomesQuote")]
    [TestCase("<a href=\"https://example.com\">message content</a>", "[message content](https://example.com)", "<a",
        TestName = "LinkTag_BecomesMarkdownLink")]
    public async Task GivenBlockTag_ShouldConvertToMarkdown(
        string comment, string expectedFragment, string removedFragment)
    {
        var sut = CreateSut();

        await SendAsync(sut, comment);

        VerifyRequestCount(Times.Once());
        Assert.That(SentMessage, Does.Contain(expectedFragment));
        Assert.That(SentMessage, Does.Contain("message content"));
        Assert.That(SentMessage, Does.Not.Contain(removedFragment));
    }

    [TestCase("br")]
    [TestCase("div")]
    public async Task GivenNotAllowedTag_ShouldRemoveTagAndKeepContent(string tag)
    {
        var sut = CreateSut();

        await SendAsync(sut, $"<{tag}> message content </{tag}>");

        VerifyRequestCount(Times.Once());
        Assert.That(SentMessage, Does.Not.Contain($"<{tag}>"));
        Assert.That(SentMessage, Does.Not.Contain($"</{tag}>"));
        Assert.That(SentMessage, Does.Contain("message content"));
    }

    // ---------- Sanitizing and escaping ----------

    [TestCase("<div><div>TEXT</div></div>", "TEXT",
        TestName = "NestedDisallowedTags_AreStripped")]
    [TestCase("<div>TEXT_1 <div>TEXT_2</div></div>", "TEXT\\_1 TEXT\\_2",
        TestName = "NestedDisallowedTags_KeepTextAndEscapeUnderscores")]
    [TestCase("<code>TEXT_1 <code>TEXT_2</code></code>", "`TEXT_1 TEXT_2`",
        TestName = "NestedCode_IsFlattenedWithoutEscaping")]
    [TestCase("<code>TEXT_1 <div>TEXT_2</div></code>", "`TEXT_1 TEXT_2`",
        TestName = "DisallowedTagInsideCode_IsStripped")]
    [TestCase("<code>TEXT_1 <b>TEXT_2</b></code>", "`TEXT_1 TEXT_2`",
        TestName = "BoldInsideCode_IsStripped")]
    [TestCase("<div>TEXT_1 <code>TEXT_2</code></div>", "TEXT\\_1 `TEXT_2`",
        TestName = "CodeInsideDisallowedTag_EscapesOnlyOutsideCode")]
    [TestCase("<b>TEXT_1 <i>TEXT_2</i></b>", "**TEXT\\_1 *TEXT\\_2***",
        TestName = "NestedInlineTags_AreConverted")]
    public async Task GivenComment_ShouldSanitizeAndConvert(string comment, string expected)
    {
        var sut = CreateSut(FluxerOptionsSetup.DefaultOptions(
            issueCommentCreatedMessageTemplate: CommentOnlyTemplate));

        await SendAsync(sut, comment);

        VerifyRequestCount(Times.Once());
        Assert.That(SentMessage, Is.EqualTo(expected));
    }

    // ---------- Helpers ----------

    private IMessengerService CreateSut(FluxerOptions? options = null)
    {
        var monitor = FluxerOptionsSetup.CreateOptionsMonitor(
            options ?? FluxerOptionsSetup.DefaultOptions());
        return new FluxerService(_fluxerClientProvider.Object, monitor.Object);
    }

    private static Task SendAsync(IMessengerService sut, string comment) =>
        sut.SendIssueNewCommentNotificationAsync(
            IssueId, AssigneeId, ContactFullName, comment, CancellationToken.None);

    private void VerifyRequestCount(Times times) =>
        _fluxerClientProvider.Verify(
            x => x.SendMessageAsync(It.IsAny<ulong>(), It.IsAny<string>()),
            times);
}