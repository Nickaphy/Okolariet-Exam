using FluentResults;

namespace Application.ErrorMessages
{
    // Catch-all for unexpected exceptions (SQL, network ...). Not shown to the user, but logged.
    // Use sparingly: for a truly critical error a crash can be better.
    public class UnexpectedError(string message) : Error(message);
}
