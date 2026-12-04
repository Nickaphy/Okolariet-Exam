using Domain.Entities;

namespace Api.Responses.NicknameResponse
{
    public record NicknameWordResponse(Guid Id, string Text)
    {
        public static NicknameWordResponse From(NicknameWord w) => new(w.Id, w.Text);
    }
}
