using Application.Commands.SessionCommands;
using Application.ErrorMessages;
using Application.OutBoundPort.ProjectRepository;
using Application.OutBoundPort.SessionRepository;
using Application.OutBoundPort.VersionRepository;
using Application.UseCases.Sessions;
using Domain.Entities;
using Domain.ValueObjects;
using Moq;
using MoqTests.TestHelpers;

// The folder is "Sessions" (not "Session"), because a namespace called
// MoqTests.UseCases.Session would hide the Session class inside this file.
namespace MoqTests.UseCases.Sessions
{
    // Spec (POST /sessions): a session plays one published version: the one given, otherwise the latest (422 if none).
    public class CreateSessionMoqTests
    {
        private static readonly CancellationToken Ct = CancellationToken.None;

        private readonly Mock<IProjectExistsAsync> projectExists = new();
        private readonly Mock<IGetLatestVersionAsync> getLatest = new();
        private readonly Mock<IGetVersionAsync> getVersion = new();
        private readonly Mock<ICreateSessionAsync> createSession = new();
        private readonly Guid projectId = Guid.NewGuid();

        public CreateSessionMoqTests()
        {
            projectExists.Setup(p => p.ProjectExistsAsync(projectId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        }

        private CreateSessionUseCase CreateUseCase() =>
            new(projectExists.Object, getLatest.Object, getVersion.Object, createSession.Object, MockTime.At(MockTime.Now));

        private PublishedVersion Version(int number) =>
            PublishedVersion.Create(projectId, number, MockTime.Now, new VersionSnapshot(Appearance.Empty, Guid.NewGuid(), []));

        [Fact]
        public async Task Session_plays_the_latest_version_and_is_saved()
        {
            getLatest.Setup(g => g.GetLatestAsync(projectId, It.IsAny<CancellationToken>())).ReturnsAsync(Version(3));

            var result = await CreateUseCase().CreateAsync(new CreateSessionCommand(projectId), Ct);

            Assert.True(result.IsSuccess);
            Assert.Equal(projectId, result.Value.ProjectId);
            Assert.Equal(3, result.Value.VersionNumber);
            Assert.Equal(MockTime.Now, result.Value.StartedAt);
            createSession.Verify(c => c.CreateSessionAsync(result.Value, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Session_plays_the_version_the_kiosk_shows()
        {
            getVersion.Setup(g => g.GetVersionAsync(projectId, 2, It.IsAny<CancellationToken>())).ReturnsAsync(Version(2));

            var result = await CreateUseCase().CreateAsync(new CreateSessionCommand(projectId, 2), Ct);

            Assert.Equal(2, result.Value.VersionNumber);
            getLatest.Verify(g => g.GetLatestAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Project_that_is_not_published_is_BusinessRuleError()
        {
            var result = await CreateUseCase().CreateAsync(new CreateSessionCommand(projectId), Ct);

            Assert.True(result.HasError<BusinessRuleError>());
            createSession.Verify(c => c.CreateSessionAsync(It.IsAny<Session>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Unknown_project_is_NotFound_and_no_session_is_saved()
        {
            var result = await CreateUseCase().CreateAsync(new CreateSessionCommand(Guid.NewGuid()), Ct);

            Assert.True(result.HasError<NotFoundError>());
            createSession.Verify(c => c.CreateSessionAsync(It.IsAny<Session>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }
}
