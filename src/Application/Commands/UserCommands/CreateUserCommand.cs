namespace Application.Commands.UserCommands
{
   public record CreateUserCommand(
    Guid SessionId,
    Guid ModdedTemplateId,
    Guid FirstWordId,
    Guid SecondWordId,
    int Number);
}