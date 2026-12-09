using Web.Api;
using Web.Api.Contracts;
using Web.Helpers;
using Web.Ports.Helpers;
using Web.Ports.Questions;

namespace Web.Adapters.Questions
{
    public class QuestionGateway(IQuestionsApi api) : IQuestionGateway
    {
        public async Task<IReadOnlyList<Question>> ListQuestions(Guid moddedTemplateId, CancellationToken cancellationToken = default)
            => (await api.ListQuestions(moddedTemplateId, cancellationToken)).Unwrap().ToList();

        public async Task<Question> CreateQuestion(Guid moddedTemplateId, QuestionInput body, CancellationToken cancellationToken = default)
            => (await api.CreateQuestion(moddedTemplateId, body, cancellationToken)).Unwrap();

        public async Task<Question> GetQuestion(Guid questionId, CancellationToken cancellationToken = default)
            => (await api.GetQuestion(questionId, cancellationToken)).Unwrap();

        // The ETag is in the response headers, so it is read out here.
        public async Task<Versioned<Question>> GetQuestionWithETag(Guid questionId, CancellationToken cancellationToken = default)
        {
            var response = await api.GetQuestion(questionId, cancellationToken);
            return new Versioned<Question>(response.Unwrap(), response.Headers?.ETag?.Tag);
        }

        public async Task<Question> UpdateQuestion(Guid questionId, QuestionInput body, string ifMatch, CancellationToken cancellationToken = default)
            => (await api.UpdateQuestion(questionId, body, ifMatch, cancellationToken)).Unwrap();

        public async Task DeleteQuestion(Guid questionId, CancellationToken cancellationToken = default)
            => (await api.DeleteQuestion(questionId, cancellationToken)).EnsureSuccess();
    }
}