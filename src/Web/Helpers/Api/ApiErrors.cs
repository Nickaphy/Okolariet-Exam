using System.Net;
using Web.Exceptions;

namespace Web.Api;

// Turns a failed API call into a short Danish sentence. The API's own texts are English and meant for developers,
// so the text is chosen from the status code.
public static class ApiErrors
{
    public const string Offline =
        "Der er ingen forbindelse til serveren. Tjek internettet, og prøv igen.";

    // overrides: a better text for one status, e.g. (HttpStatusCode.Conflict, "Ordet findes allerede.").
    public static string For(Exception exception, params (HttpStatusCode Status, string Message)[] overrides)
    {
        if (exception is not GatewayException gateway) return Offline;

        foreach (var (status, message) in overrides)
        {
            if (gateway.StatusCode == status) return message;
        }

        return Describe(gateway.StatusCode);
    }

    public static string Describe(HttpStatusCode status) => status switch
    {
        HttpStatusCode.BadRequest => "Noget af det udfyldte er ikke gyldigt.",
        HttpStatusCode.Unauthorized => "Du er blevet logget ud. Log ind igen.",
        HttpStatusCode.Forbidden => "Du har ikke adgang til at gøre dette.",
        HttpStatusCode.NotFound => "Det findes ikke længere. Måske har en anden slettet det.",
        HttpStatusCode.Conflict => "Det kan ikke lade sig gøre, fordi det stadig bliver brugt.",
        HttpStatusCode.PreconditionFailed => "En anden har foretaget ændringer. Hent siden igen, og prøv igen.",
        HttpStatusCode.RequestEntityTooLarge => "Filen er for stor.",
        HttpStatusCode.UnprocessableEntity => "Det er ikke tilladt her.",
        HttpStatusCode.TooManyRequests => "For mange forsøg. Vent lidt, og prøv igen.",
        >= HttpStatusCode.InternalServerError => "Der skete en fejl på serveren. Prøv igen om lidt.",
        _ => "Noget gik galt. Prøv igen."
    };
}
