using Application.Commands.ProjectCommands;            // UpdateProjectCommand
using Application.ErrorMessages;                       // NotFoundError, BusinessRuleError, Precondition*Error
using Application.Helpers;                             // ETags
using Application.OutBoundPort.IProjectRepository;     // IGetProjectByIdAsync, IModdedTemplateBelongsToProjectAsync, IUpdateProjectAsync
using Application.UseCases.Projects;                   // UpdateProjectUseCase
using Domain.Entities;                                 // Project
using Moq;

namespace MoqTests.UseCases.Projects
{
    public class UpdateProjectMoqTests
    {
        private static readonly CancellationToken Ct = CancellationToken.None;

        private readonly Mock<IGetProjectByIdAsync> getById = new();
        private readonly Mock<IModdedTemplateBelongsToProjectAsync> belongs = new();
        private readonly Mock<IUpdateProjectAsync> update = new();

        private readonly Project project = Project.Create("Havets Hus");

        public UpdateProjectMoqTests()
        {
            getById.Setup(g => g.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);
        }

        private UpdateProjectUseCase CreateUseCase() => new(getById.Object, belongs.Object, update.Object);

        private void AssertUnchanged()
        {
            Assert.Equal("Havets Hus", project.Name);
            Assert.Null(project.MainModdedTemplateId);
            update.Verify(u => u.UpdateAsync(It.IsAny<Project>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        // Save a start screen owned by the project so its entry point stays within the exhibition.
        [Fact]
        public async Task Update_with_a_start_screen_from_this_project_is_saved()
        {
            var startScreen = Guid.NewGuid();
            belongs.Setup(b => b.BelongsToProjectAsync(startScreen, project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            var result = await CreateUseCase().UpdateAsync(new UpdateProjectCommand(project.Id, " Nyt navn ", startScreen, null, "*"), Ct);

            Assert.True(result.IsSuccess);
            Assert.Equal("Nyt navn", project.Name);
            Assert.Equal(startScreen, project.MainModdedTemplateId);
            update.Verify(u => u.UpdateAsync(project, It.IsAny<CancellationToken>()), Times.Once);
        }

        // Reject a start screen from another project so one exhibition cannot start inside another.
        [Fact]
        public async Task Start_screen_from_another_project_is_BusinessRuleError()
        {
            var result = await CreateUseCase().UpdateAsync(new UpdateProjectCommand(project.Id, "Nyt navn", Guid.NewGuid(), null, "*"), Ct);

            Assert.True(result.HasError<BusinessRuleError>());
            AssertUnchanged();
        }

        // Skip the ownership lookup when there is no start screen to validate.
        [Fact]
        public async Task Without_a_start_screen_nothing_is_checked()
        {
            var result = await CreateUseCase().UpdateAsync(new UpdateProjectCommand(project.Id, "Nyt navn", null, null, "*"), Ct);

            Assert.True(result.IsSuccess);
            belongs.Verify(b => b.BelongsToProjectAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        // Return NotFound for a missing project so no project is updated.
        [Fact]
        public async Task Unknown_project_is_NotFound()
        {
            var result = await CreateUseCase().UpdateAsync(new UpdateProjectCommand(Guid.NewGuid(), "Nyt navn", null, null, "*"), Ct);

            Assert.True(result.HasError<NotFoundError>());
            update.Verify(u => u.UpdateAsync(It.IsAny<Project>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        // Reject an empty name and preserve the project so an invalid edit cannot erase the label.
        [Fact]
        public async Task Empty_name_is_BusinessRuleError_and_nothing_changes()
        {
            var result = await CreateUseCase().UpdateAsync(new UpdateProjectCommand(project.Id, "  ", null, null, "*"), Ct);

            Assert.True(result.HasError<BusinessRuleError>());
            AssertUnchanged();
        }

        // Require If-Match so the caller declares which project version it expects to update.
        [Fact]
        public async Task Missing_IfMatch_is_PreconditionRequired_and_nothing_changes()
        {
            var result = await CreateUseCase().UpdateAsync(new UpdateProjectCommand(project.Id, "Nyt navn", null, null, null), Ct);

            Assert.True(result.HasError<PreconditionRequiredError>());
            AssertUnchanged();
        }

        // Reject a stale ETag so concurrent edits do not overwrite newer project data.
        [Fact]
        public async Task Stale_IfMatch_is_PreconditionFailed_and_nothing_changes()
        {
            var result = await CreateUseCase().UpdateAsync(new UpdateProjectCommand(project.Id, "Nyt navn", null, null, "\"forældet\""), Ct);

            Assert.True(result.HasError<PreconditionFailedError>());
            AssertUnchanged();
        }

        // Accept the current ETag so a client editing the latest project version can save.
        [Fact]
        public async Task Current_ETag_is_accepted()
        {
            var etag = ETags.For(project);

            var result = await CreateUseCase().UpdateAsync(new UpdateProjectCommand(project.Id, "Nyt navn", null, null, etag), Ct);

            Assert.True(result.IsSuccess);
            Assert.NotEqual(etag, ETags.For(project)); // the new content has a new tag
        }
    }
}
