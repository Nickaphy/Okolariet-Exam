using Api.Responses;
using Domain.Entities;

namespace Api.Responses.UserResponses
{
    // A saved highscore (a guest's nickname and score for one quiz).
    public record UserResponse(Guid Id, string Nickname, Guid ModdedTemplateId, ScoreResponse Score)
    {
        public static UserResponse From(User user) => new(
            user.Id,
            user.NickName,
            user.ModdedTemplateId,
            new ScoreResponse(user.Score.Correct, user.Score.TotalQuestions, user.Score.Percentage));
    }
}
