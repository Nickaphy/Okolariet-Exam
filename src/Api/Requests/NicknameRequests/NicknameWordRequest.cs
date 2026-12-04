using System.ComponentModel.DataAnnotations;

namespace Api.Requests.NicknameRequests
{
    // Min 2, max 20 characters; allows A-Z, a-z and the Danish letters ÆØÅæøå.
    public record NicknameWordRequest(
        [Required, StringLength(20, MinimumLength = 2),
     RegularExpression("^[A-Za-zÆØÅæøå]+$")] string Text);
}
