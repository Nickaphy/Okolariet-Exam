using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Application.ErrorMessages;
using Application.Helpers;
using Application.InBoundPort.IStatisticsUseCases;
using Application.OutBoundPort.IProjectRepository;
using Application.OutBoundPort.IQuestionRepository;
using Application.OutBoundPort.IStatisticsRepository;
using FluentResults;
using Domain.Exceptions;

namespace Application.UseCases.Statistics
{
    // The four Statistics use cases. They are small, so they share one file.
    // Infrastructure only counts; the percentages are worked out here (Percent.Of).

    public class GetProjectStatisticsUseCase(IProjectExistsAsync exists, IGetProjectResultCountsAsync counts, ILogger<GetProjectStatisticsUseCase>? logger = null) : IGetProjectStatisticsUseCase
    {
        // Unexpected errors (e.g. the database is down) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out; in the app ASP.NET always hands in the real logger.
        private readonly ILogger log = logger ?? NullLogger<GetProjectStatisticsUseCase>.Instance;

        public async Task<Result<ProjectStatistics>> GetAsync(Guid projectId, CancellationToken ct)
        {
            try
            {
                if (!await exists.ProjectExistsAsync(projectId, ct))
                    return Result.Fail<ProjectStatistics>(new NotFoundError("Project not found."));

                var c = await counts.GetProjectResultCountsAsync(projectId, ct);
                return Result.Ok(new ProjectStatistics(projectId, c.TotalSessions, c.TotalAnswers, Percent.Of(c.CorrectAnswers, c.TotalAnswers)));
            }
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(GetProjectStatisticsUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }

    public class GetQuestionStatisticsUseCase(IGetQuestionByIdAsync getQuestion, IGetQuestionResultCountsAsync counts, ILogger<GetQuestionStatisticsUseCase>? logger = null) : IGetQuestionStatisticsUseCase
    {
        // Unexpected errors (e.g. the database is down) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out; in the app ASP.NET always hands in the real logger.
        private readonly ILogger log = logger ?? NullLogger<GetQuestionStatisticsUseCase>.Instance;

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
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(GetQuestionStatisticsUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }

    public class DeleteProjectResultsUseCase(IProjectExistsAsync exists, IDeleteProjectResultsAsync delete, ILogger<DeleteProjectResultsUseCase>? logger = null) : IDeleteProjectResultsUseCase
    {
        // Unexpected errors (e.g. the database is down) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out; in the app ASP.NET always hands in the real logger.
        private readonly ILogger log = logger ?? NullLogger<DeleteProjectResultsUseCase>.Instance;

        public async Task<Result> DeleteAsync(Guid projectId, CancellationToken ct)
        {
            try
            {
                if (!await exists.ProjectExistsAsync(projectId, ct))
                    return Result.Fail(new NotFoundError("Project not found."));

                await delete.DeleteProjectResultsAsync(projectId, ct);
                return Result.Ok();
            }
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(DeleteProjectResultsUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }

    public class DeleteQuestionResultsUseCase(IGetQuestionByIdAsync getQuestion, IDeleteQuestionResultsAsync delete, ILogger<DeleteQuestionResultsUseCase>? logger = null) : IDeleteQuestionResultsUseCase
    {
        // Unexpected errors (e.g. the database is down) are logged here; the user only gets a general message.
        // Optional only so unit tests can leave it out; in the app ASP.NET always hands in the real logger.
        private readonly ILogger log = logger ?? NullLogger<DeleteQuestionResultsUseCase>.Instance;

        public async Task<Result> DeleteAsync(Guid questionId, CancellationToken ct)
        {
            try
            {
                if (await getQuestion.GetQuestionByIdAsync(questionId, ct) is null)
                    return Result.Fail(new NotFoundError("Question not found."));

                await delete.DeleteQuestionResultsAsync(questionId, ct);
                return Result.Ok();
            }
            catch (DomainException ex)   // a rule in the domain was broken (Domain/Exceptions): the message is safe to show
            {
                return Result.Fail(DomainErrors.From(ex));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)   // database down, a bug ...: log it, show nothing
            {
                log.LogError(ex, "Unexpected error in {UseCase}.", nameof(DeleteQuestionResultsUseCase));
                return Result.Fail(new UnexpectedError("An unexpected error occurred."));
            }
        }
    }
}
