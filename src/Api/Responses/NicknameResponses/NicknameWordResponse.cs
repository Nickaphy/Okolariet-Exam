using Domain.Entities;

namespace Api.Responses.NicknameResponses
{
    public record NicknameWordResponse(Guid Id, string Text)
    {
        public static NicknameWordResponse From(NicknameWord w) => new(w.Id, w.Text);
    }
}
