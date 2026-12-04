using Application.Helpers;
using Domain.Entities;

namespace Application.OutBoundPort.IUserRepository;

public interface IListUsersAsync
{
    // The optional quiz filter is applied before counting and paging.
    // bestScore = Score.Percentage descending, newest = CreatedAt descending, Id as tie-breaker.
    // TotalCount is the filtered count before paging.
    Task<PagedList<User>> ListAsync(
        Guid? moddedTemplateId,
        string sort,
        int page,
        int pageSize,
        CancellationToken ct);
}