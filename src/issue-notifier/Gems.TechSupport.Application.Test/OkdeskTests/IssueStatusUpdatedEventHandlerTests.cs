using Gems.TechSupport.Application.Abstractions.Okdesk;
using Gems.TechSupport.Application.EventHandlers;
using Gems.TechSupport.Application.Requests;
using Gems.TechSupport.Domain.Enums;
using Gems.TechSupport.Domain.Events;
using Moq;
using NUnit.Framework;

namespace Gems.TechSupport.Application.Test.OkdeskTests
{
    [TestFixture]
    internal class IssueStatusUpdatedEventHandlerTests
    {
        private IssueStatusUpdatedEventHandler _sut = null!;
        private Mock<IOkdeskNotificationTemplatesProvider> _notificationProviderMock = null!;
        private Mock<IOkdeskService> _okdeskServiceMock = null!;

        [SetUp]
        public void SetUp()
        {
            _notificationProviderMock = new Mock<IOkdeskNotificationTemplatesProvider>();
            _okdeskServiceMock = new Mock<IOkdeskService>();

            _sut = new IssueStatusUpdatedEventHandler(_notificationProviderMock.Object, _okdeskServiceMock.Object);
        }

        [TestCase(IssueStatus.Opened, IssueStatus.InWork, "Шаблон")]
        public async Task Handle_WhenOldAndNewStatusesMapToSameTemplate_PostsComment(
            IssueStatus oldStatus,
            IssueStatus newStatus,
            string expectedContent)
        {
            var statusEvent = new IssueStatusUpdatedEvent(1, 10, "User", oldStatus, newStatus);

            _notificationProviderMock
                .Setup(x => x.GetStatusUpdatedTemplate(oldStatus))
                .Returns(expectedContent);

            _notificationProviderMock
                .Setup(x => x.GetStatusUpdatedTemplate(newStatus))
                .Returns(expectedContent);

            await _sut.Handle(statusEvent, CancellationToken.None);

            _okdeskServiceMock.Verify(x => x.PostCommentAsync(
                It.Is<PostIssueCommentRequest>(r => r.Content == expectedContent),
                It.IsAny<CancellationToken>()), Times.Once);
        }
    }
}