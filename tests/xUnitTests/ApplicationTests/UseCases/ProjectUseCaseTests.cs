using Application.Commands.ProjectCommands;   // CreateProjectCommand, UpdateProjectCommand, DeleteProjectCommand
using Application.ErrorMessages;              // NotFoundError, BusinessRuleError, UnexpectedError
using Application.UseCases.Projects;          // CreateProjectUseCase, UpdateProjectUseCase
using Domain.Entities;                        // Project
using Domain.ValueObjects;                    // Appearance
using xUnitTests.ApplicationTests.Fakes;      // FakeProjectStore

namespace xUnitTests.ApplicationTests.UseCases
{
    // ListProjectsUseCase, GetProjectUseCase and DeleteProjectUseCase live in MoreProjectUseCases.cs without a namespace,
    // so they need no using.
    public class ProjectUseCaseTests
    {
        private static readonly CancellationToken Ct = CancellationToken.None;
        private readonly FakeProjectStore store = new();

        private Project AddProject(string name = "Havet")
        {
            var project = Project.Create(name);
            store.Projects.Add(project);
            return project;
        }

        private UpdateProjectUseCase UpdateUseCase() => new(store, store, store);

        // Create

        // Save and return the new project so the caller receives the project it can work with.
        [Fact]
        public async Task Create_saves_and_returns_the_project()
        {
            var result = await new CreateProjectUseCase(store).CreateAsync(new CreateProjectCommand("Havet", null, null), Ct);

            Assert.True(result.IsSuccess);
            Assert.Equal("Havet", result.Value.Name);
            Assert.Contains(result.Value, store.Projects);
        }

        // Reject a start screen at creation because the new project has no pages of its own yet.
        [Fact]
        public async Task Create_with_start_screen_is_BusinessRuleError_and_saves_nothing()
        {
            // A new project has no screens yet, so it cannot have a start screen.
            var result = await new CreateProjectUseCase(store).CreateAsync(new CreateProjectCommand("Havet", Guid.NewGuid(), null), Ct);

            Assert.True(result.HasError<BusinessRuleError>());
            Assert.Empty(store.Projects);
        }

        // Reject an invalid name before saving so a bad project label does not enter storage.
        [Fact]
        public async Task Create_with_invalid_name_is_BusinessRuleError_and_saves_nothing()
        {
            var result = await new CreateProjectUseCase(store).CreateAsync(new CreateProjectCommand("", null, null), Ct);

            Assert.True(result.HasError<BusinessRuleError>());
            Assert.Empty(store.Projects);
        }

        // Return an unexpected error when storage fails so a failed insert is not reported as
        // success.
        [Fact]
        public async Task Create_when_saving_fails_is_UnexpectedError()
        {
            store.FailOnSave = true;

            var result = await new CreateProjectUseCase(store).CreateAsync(new CreateProjectCommand("Havet", null, null), Ct);

            Assert.True(result.HasError<UnexpectedError>());
        }

        // Update

        // Save the changed project so later reads reflect the edit.
        [Fact]
        public async Task Update_changes_and_saves_the_project()
        {
            var project = AddProject();
            var appearance = new Appearance("#0A6E8A", null, null, null);

            var result = await UpdateUseCase().UpdateAsync(new UpdateProjectCommand(project.Id, "Skoven", null, appearance, "*"), Ct);

            Assert.True(result.IsSuccess);
            Assert.Equal("Skoven", project.Name);
            Assert.Equal(appearance, project.Appearance);
            Assert.Equal(1, store.UpdateCount);
        }

        // Return NotFound for an unknown project so no other project can be updated.
        [Fact]
        public async Task Update_unknown_project_is_NotFound()
        {
            var result = await UpdateUseCase().UpdateAsync(new UpdateProjectCommand(Guid.NewGuid(), "Skoven", null, null, "*"), Ct);

            Assert.True(result.HasError<NotFoundError>());
        }

        // Accept the project's own page as the start screen so the exhibition opens inside that
        // project.
        [Fact]
        public async Task Update_with_start_screen_from_this_project_sets_it()
        {
            var project = AddProject();
            var screen = Guid.NewGuid();
            store.Screens.Add((screen, project.Id));

            var result = await UpdateUseCase().UpdateAsync(new UpdateProjectCommand(project.Id, "Havet", screen, null, "*"), Ct);

            Assert.True(result.IsSuccess);
            Assert.Equal(screen, project.MainModdedTemplateId);
        }

        // Reject another project's start screen before saving so the exhibition cannot start in the
        // wrong project.
        [Fact]
        public async Task Update_with_start_screen_from_another_project_is_BusinessRuleError_and_saves_nothing()
        {
            var project = AddProject();
            var screen = Guid.NewGuid();
            store.Screens.Add((screen, Guid.NewGuid()));   // the screen exists, but in another project

            var result = await UpdateUseCase().UpdateAsync(new UpdateProjectCommand(project.Id, "Havet", screen, null, "*"), Ct);

            Assert.True(result.HasError<BusinessRuleError>());
            Assert.Null(project.MainModdedTemplateId);
            Assert.Equal(0, store.UpdateCount);
        }

        // Reject an invalid name and preserve the previous one so the failed edit leaves the
        // project usable.
        [Fact]
        public async Task Update_with_invalid_name_is_BusinessRuleError_and_keeps_old_name()
        {
            var project = AddProject();

            var result = await UpdateUseCase().UpdateAsync(new UpdateProjectCommand(project.Id, "", null, null, "*"), Ct);

            Assert.True(result.HasError<BusinessRuleError>());
            Assert.Equal("Havet", project.Name);
            Assert.Equal(0, store.UpdateCount);
        }

        // Get

        // Return the stored project so callers can open the selected exhibition.
        [Fact]
        public async Task Get_returns_the_project()
        {
            var project = AddProject();

            var result = await new GetProjectUseCase(store).GetAsync(project.Id, Ct);

            Assert.Same(project, result.Value);
        }

        // Return NotFound for an absent project so callers can distinguish a bad ID from a
        // successful read.
        [Fact]
        public async Task Get_unknown_is_NotFound()
        {
            var result = await new GetProjectUseCase(store).GetAsync(Guid.NewGuid(), Ct);

            Assert.True(result.HasError<NotFoundError>());
        }

        // List

        // Return the requested slice and total so clients can show the right page and page count.
        [Fact]
        public async Task List_returns_the_requested_page_and_the_total_count()
        {
            AddProject("C");
            AddProject("A");
            AddProject("B");

            var result = await new ListProjectsUseCase(store).ListAsync(page: 2, pageSize: 2, Ct);

            Assert.Equal(new[] { "C" }, result.Value.Items.Select(p => p.Name));
            Assert.Equal(2, result.Value.Page);
            Assert.Equal(3, result.Value.TotalCount);
        }

        // Delete

        // Remove the selected project so it no longer appears in the project store.
        [Fact]
        public async Task Delete_removes_the_project()
        {
            var project = AddProject();

            var result = await new DeleteProjectUseCase(store, store).DeleteAsync(new DeleteProjectCommand(project.Id), Ct);

            Assert.True(result.IsSuccess);
            Assert.Empty(store.Projects);
        }

        // Return NotFound for a missing project so nothing else is removed.
        [Fact]
        public async Task Delete_unknown_is_NotFound()
        {
            var result = await new DeleteProjectUseCase(store, store).DeleteAsync(new DeleteProjectCommand(Guid.NewGuid()), Ct);

            Assert.True(result.HasError<NotFoundError>());
        }
    }
}
