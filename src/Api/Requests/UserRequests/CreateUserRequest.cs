using NicknameSelectionRequest = Api.Requests.NicknameRequests.NicknameSelectionRequest;

namespace Api.Requests.UserRequests
{
   public record CreateUserRequest(Guid SessionId, Guid ModdedTemplateId, NicknameSelectionRequest Nickname); 
}