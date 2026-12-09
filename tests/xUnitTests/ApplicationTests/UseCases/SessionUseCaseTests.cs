using Application.Commands.SessionCommands;
using Application.ErrorMessages;
using Application.Models;
using Application.UseCases.Sessions;
using Domain.Entities;
using xUnitTests.ApplicationTests.Fakes;

namespace xUnitTests.ApplicationTests.UseCases
{
    public class SessionUseCaseTests
    {
        private static readonly CancellationToken Ct = CancellationToken.None;
        private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        private readonly FakeSessionRepository repo = new();
        private readonly FakeVersionRepository versions = new();

        private CreateSessionUseCase CreateUseCase() => new(repo, versions, versions, repo, new FixedTimeProvider(Now));

        private void Publish(int versionNumber) =>
            versions.Versions.Add(PublishedVersion.Create(repo.ProjectId, versionNumber, Now, FakeVersionRepository.EmptySnapshot()));

        [Fact]
        public async Task Create_plays_the_latest_version_when_none_is_given()
        {
            Publish(1);
            Publish(2);

            var result = await CreateUseCase().CreateAsync(new CreateSessionCommand(repo.ProjectId), Ct);

            Assert.True(result.IsSuccess);
            Assert.Same(repo.Session, result.Value);
            Assert.Equal(2, result.Value.VersionNumber);
            Assert.Equal(Now, result.Value.StartedAt);
        }

        [Fact]
        public async Task Create_plays_the_version_the_kiosk_shows()
        {
            Publish(1);
            Publish(2);

            var result = await CreateUseCase().CreateAsync(new CreateSessionCommand(repo.ProjectId, 1), Ct);

            Assert.Equal(1, result.Value.VersionNumber);
        }

        [Fact]
        public async Task Create_for_a_project_that_is_not_published_is_BusinessRuleError()
        {
            var result = await CreateUseCase().CreateAsync(new CreateSessionCommand(repo.ProjectId), Ct);

            Assert.True(result.HasError<BusinessRuleError>());
            Assert.Null(repo.Session);
        }

        [Fact]
        public async Task Create_with_unknown_version_is_BusinessRuleError()
        {
            Publish(1);

            var result = await CreateUseCase().CreateAsync(new CreateSessionCommand(repo.ProjectId, 7), Ct);

            Assert.True(result.HasError<BusinessRuleError>());
        }

        [Fact]
        public async Task Create_with_unknown_project_is_NotFound()
        {
            var result = await CreateUseCase().CreateAsync(new CreateSessionCommand(Guid.NewGuid()), Ct);

            Assert.True(result.HasError<NotFoundError>());
            Assert.Null(repo.Session);
        }

        [Fact]
        public async Task Get_returns_session_summary()
        {
            var summary = new SessionSummary(Guid.NewGuid(), DateTimeOffset.UnixEpoch, 4, 2, 1, 25, 50);
            repo.Summary = summary;
            var useCase = new GetSessionUseCase(repo);

            var result = await useCase.GetAsync(summary.Id, Ct);

            Assert.True(result.IsSuccess);
            Assert.Equal(summary, result.Value);
        }
    }
}
