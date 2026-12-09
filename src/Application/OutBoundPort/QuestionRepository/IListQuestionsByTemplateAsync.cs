using Domain.Entities;

namespace Application.OutBoundPort.QuestionRepository
{
    public interface IListQuestionsByTemplateAsync
    {
        Task<IReadOnlyList<Question>> ListQuestionsByTemplateAsync(Guid moddedTemplateId, CancellationToken ct);
    }
}