using System.Diagnostics;
using Application.ErrorMessages;
using Application.Helpers;
using Application.InBoundPort.IStatisticsUseCases;
using Application.OutBoundPort.IProjectRepository;
using Application.OutBoundPort.IQuestionRepository;
using Application.OutBoundPort.IStatisticsRepository;
using FluentResults;

namespace Application.UseCases.Statistics
{
    // The four Statistics use cases. They are small, so they share one file.
    // Infrastructure only counts; the percentages are worked out here (Percent.Of).

    public class GetProjectStatisticsUseCase(IProjectExistsAsync exists, IGetProjectResultCountsAsync counts) : IGetProjectStatisticsUseCase
    {
        public async Task<Result<ProjectStatistics>> GetAsync(Guid projectId, CancellationToken ct)
        {
            try
            {
                if (!await exists.ProjectExistsAsync(projectId, ct))
                    return Result.Fail<ProjectStatistics>(new NotFoundError("Project not found."));

                var c = await counts.GetProjectResultCountsAsync(projectId, ct);
                return Result.Ok(new ProjectStatistics(projectId, c.TotalSessions, c.TotalAnswers, Percent.Of(c.CorrectAnswers, c.TotalAnswers)));
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Infrastructure Failure: {ex.Message}");
                return Result.Fail<ProjectStatistics>(new UnexpectedError("An unexpected error occurred while reading project statistics."));
            }
        }
    }

    public class GetQuestionStatisticsUseCase(IGetQuestionByIdAsync getQuestion, IGetQuestionResultCountsAsync counts) : IGetQuestionStatisticsUseCase
    {
        public async Task<Result<QuestionStatistics>> GetAsync(Guid questionId, CancellationToken ct)
        {
            try
            {
                if (await getQuestion.GetQuestionByIdAsync(questionId, ct) is null)
                    return Result.Fail<QuestionStatistics>(new NotFoundError("Question not found."));

                var c = await counts.GetQuestionResultCountsAsync(questionId, ct);
                var total = c.Answers.Sum(a => a.Count);
                var answers = c.Answers
                    .Select(a => new AnswerStatistic(a.AnswerId, a.Count, Percent.Of(a.Count, total)))
                    .ToList();

                return Result.Ok(new QuestionStatistics(questionId, total, Percent.Of(c.CorrectAnswers, total), answers));
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Infrastructure Failure: {ex.Message}");
                return Result.Fail<QuestionStatistics>(new UnexpectedError("An unexpected error occurred while reading question statistics."));
            }
        }
    }

    public class DeleteProjectResultsUseCase(IProjectExistsAsync exists, IDeleteProjectResultsAsync delete) : IDeleteProjectResultsUseCase
    {
        public async Task<Result> DeleteAsync(Guid projectId, CancellationToken ct)
        {
            try
            {
                if (!await exists.ProjectExistsAsync(projectId, ct))
                    return Result.Fail(new NotFoundError("Project not found."));

                await delete.DeleteProjectResultsAsync(projectId, ct);
                return Result.Ok();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Infrastructure Failure: {ex.Message}");
                return Result.Fail(new UnexpectedError("An unexpected error occurred while deleting project results."));
            }
        }
    }

    public class DeleteQuestionResultsUseCase(IGetQuestionByIdAsync getQuestion, IDeleteQuestionResultsAsync delete) : IDeleteQuestionResultsUseCase
    {
        public async Task<Result> DeleteAsync(Guid questionId, CancellationToken ct)
        {
            try
            {
                if (await getQuestion.GetQuestionByIdAsync(questionId, ct) is null)
                    return Result.Fail(new NotFoundError("Question not found."));

                await delete.DeleteQuestionResultsAsync(questionId, ct);
                return Result.Ok();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Infrastructure Failure: {ex.Message}");
                return Result.Fail(new UnexpectedError("An unexpected error occurred while deleting question results."));
            }
        }
    }
}
