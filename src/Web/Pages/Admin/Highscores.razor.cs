using Microsoft.AspNetCore.Components;
using Web.Api;
using Web.Api.Contracts;
using Web.Components;
using Web.Helpers;

namespace Web.Pages.Admin
{
    public partial class Highscores
    {
        private enum DialogKind { None, ClearBoard, ResetQuestion, DeleteResults }

        // Players = scores saved in total (not only the top 10).
        private sealed record QuizBoard(ModdedTemplate Quiz, IReadOnlyList<User> Top, int Players);

        private LoadState projectsState = LoadState.Loading;
        private List<Project> projects = [];
        private string? projectsError;
        private Guid? selectedId;

        private LoadState dataState = LoadState.Loading;
        private string? dataError;
        private ProjectStatistics? stats;
        private List<QuizBoard> boards = [];

        private Notice? notice;
        private DialogKind dialog;
        private ModdedTemplate? activeQuiz;
        private Question? activeQuestion;

        private Project? SelectedProject => projects.FirstOrDefault(p => p.Id == selectedId);

        protected override Task OnInitializedAsync() => LoadProjectsAsync();

        private async Task LoadProjectsAsync()
        {
            projectsState = LoadState.Loading;

            var (all, error) = await ApiCall.GetAll(page => ProjectGateway.ListProjects(page, 100));
            if (error is not null)
            {
                projectsError = error;
                projectsState = LoadState.Failed;
                return;
            }

            projects = all.OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            projectsState = LoadState.Loaded;

            // Show the first exhibition straight away so the page is never empty.
            if (selectedId is null && projects.Count > 0)
            {
                selectedId = projects[0].Id;
                await LoadDataAsync();
            }
        }

        // Everything for one exhibition, in three rounds (each needs the one before):
        // 1. totals, template definitions and page list; 2. every quiz page in full (the list has no questions); 3. the top 10 of every quiz.
        private async Task LoadDataAsync()
        {
            if (selectedId is not { } projectId) return;

            dataState = LoadState.Loading;
            dataError = null;

            var statsTask = ApiCall.Get(() => StatisticsGateway.GetProjectStatistics(projectId));
            var templatesTask = ApiCall.Get(() => TemplateGateway.ListTemplates());
            var pagesTask = ApiCall.Get(() => ModdedTemplateGateway.ListModdedTemplates(projectId));

            var (projectStats, statsError) = await statsTask;
            var (templates, templatesError) = await templatesTask;
            var (pages, pagesError) = await pagesTask;
            var error1 = statsError ?? templatesError ?? pagesError;
            if (error1 is not null)
            {
                ShowDataError(projectId, error1);
                return;
            }

            // Only quiz pages with questions have highscores (not a quiz's start or result page).
            var quizTypes = templates!.Where(t => t.QuestionRules is not null).Select(t => t.Type).ToHashSet();
            var quizIds = pages!.Where(p => quizTypes.Contains(p.TemplateType)).OrderBy(p => p.SortOrder).Select(p => p.Id);

            var quizResults = await Task.WhenAll(quizIds.Select(id => ApiCall.Get(() => ModdedTemplateGateway.GetModdedTemplate(id))));
            var error2 = FirstError(quizResults.Select(r => r.Error));
            if (error2 is not null)
            {
                ShowDataError(projectId, error2);
                return;
            }
            var quizzes = quizResults.Select(r => r.Value!).ToList();

            var userResults = await Task.WhenAll(quizzes.Select(q => ApiCall.Get(() => UserGateway.ListUsers(q.Id, Sort.BestScore, 1, 10))));
            var error3 = FirstError(userResults.Select(r => r.Error));
            if (error3 is not null)
            {
                ShowDataError(projectId, error3);
                return;
            }

            if (selectedId != projectId) return;   // the user picked another exhibition while this was loading

            stats = projectStats;
            boards = quizzes
                .Zip(userResults, (quiz, users) => new QuizBoard(quiz, users.Value!.Items.ToList(), users.Value.TotalCount))
                .ToList();
            dataState = LoadState.Loaded;
        }

        private static string? FirstError(IEnumerable<string?> errors) => errors.FirstOrDefault(e => e is not null);

        private void ShowDataError(Guid projectId, string error)
        {
            if (selectedId != projectId) return;
            dataError = error;
            dataState = LoadState.Failed;
        }

        private async Task OnProjectChanged(ChangeEventArgs e)
        {
            if (!Guid.TryParse(e.Value?.ToString(), out var id) || id == selectedId) return;

            selectedId = id;
            notice = null;
            await LoadDataAsync();
        }

        private static IEnumerable<Question> QuestionsOf(ModdedTemplate quiz) =>
            quiz.Questions?.OrderBy(q => q.SortOrder) ?? Enumerable.Empty<Question>();

        private static string ScoreText(User user) =>
            user.Score is null
                ? "–"
                : $"{user.Score.Correct} af {user.Score.TotalQuestions} · {Display.Percent(user.Score.Percentage)}";

        private void AskClear(ModdedTemplate quiz)
        {
            activeQuiz = quiz;
            dialog = DialogKind.ClearBoard;
        }

        private void AskReset(Question question)
        {
            activeQuestion = question;
            dialog = DialogKind.ResetQuestion;
        }

        private void AskDeleteResults() => dialog = DialogKind.DeleteResults;

        private void CloseDialog()
        {
            dialog = DialogKind.None;
            activeQuiz = null;
            activeQuestion = null;
        }

        private Task<string?> ClearBoardAsync() =>
            ApiCall.Run(() => UserGateway.DeleteQuizUsers(activeQuiz!.Id), ignoreNotFound: true);

        private Task<string?> ResetQuestionAsync() =>
            ApiCall.Run(() => StatisticsGateway.DeleteQuestionResults(activeQuestion!.Id), ignoreNotFound: true);

        private Task<string?> DeleteResultsAsync() =>
            ApiCall.Run(() => StatisticsGateway.DeleteProjectResults(selectedId!.Value), ignoreNotFound: true);

        private Task OnBoardCleared() => Finish("Highscores er ryddet.");

        private Task OnQuestionReset() => Finish("Svarene til spørgsmålet er nulstillet.");

        private Task OnResultsDeleted() => Finish("Alle resultater for udstillingen er slettet.");

        private async Task Finish(string text)
        {
            CloseDialog();
            notice = Notice.Success(text);
            await LoadDataAsync();
        }
    }
}
