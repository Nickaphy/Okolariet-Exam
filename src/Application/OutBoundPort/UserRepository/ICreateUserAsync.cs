using Domain.Entities;

namespace Application.OutBoundPort.UserRepository
{
    public interface ICreateUserAsync
    {
        // True when saved; false if the SessionId and ModdedTemplateId combination already exists.
        Task<bool> CreateUserAsync(User user, CancellationToken ct);
    }
}