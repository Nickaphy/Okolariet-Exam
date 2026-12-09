namespace Domain.Entities.AuthEntities
{
    // Failed login attempts for one e-mail. 5 failures lock it for 15 minutes (see LoginUseCase).
    public class LoginLockout
    {
        public string Email { get; init; } = "";
        public int FailedAttempts { get; set; }
        public DateTimeOffset? LockedUntil { get; set; }
    }
}
