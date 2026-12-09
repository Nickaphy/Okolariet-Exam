using Web.Api.Contracts;
using Web.Ports.Helpers;


namespace Web.Ports.Questions
{
    public interface IQuestionGateway
    {
        Task<IReadOnlyList<Question>> ListQuestions(Guid moddedTemplateId, CancellationToken cancellationToken = default);
        Task<Question> CreateQuestion(Guid moddedTemplateId, QuestionInput body, CancellationToken cancellationToken = default);
        Task<Question> GetQuestion(Guid questionId, CancellationToken cancellationToken = default);

        // Also returns the question's ETag, needed as If-Match by UpdateQuestion.
        Task<Versioned<Question>> GetQuestionWithETag(Guid questionId, CancellationToken cancellationToken = default);
        Task<Question> UpdateQuestion(Guid questionId, QuestionInput body, string ifMatch, CancellationToken cancellationToken = default);
        Task DeleteQuestion(Guid questionId, CancellationToken cancellationToken = default);
    }
}