using Application.Auth;                        // JwtSettings
using Application.Commands.AuthCommands;       // LoginCommand, RefreshTokenCommand, LogoutCommand
using Application.ErrorMessages;               // UnauthorizedError, TooManyRequestsError
using Application.Helpers;                     // TokenIssuer
using Application.UseCases.Auth;               // LoginUseCase, RefreshTokensUseCase, LogoutUseCase
using Domain.Entities;                         // StaffMember
using Domain.Entities.AuthEntities;            // StaffLogin, RefreshToken, LoginLockout
using Application.Commands.StaffCommands;      // SetStaffPasswordCommand
using Application.UseCases.Staff;              // SetStaffPasswordUseCase
using Domain.Enums;                            // StaffRole
using Microsoft.Extensions.Options;            // Options.Create
using xUnitTests.ApplicationTests.Fakes;       // fakes

namespace xUnitTests.ApplicationTests.UseCases
{
    public class AuthUseCaseTests
    {
        private static readonly CancellationToken Ct = CancellationToken.None;
        private static readonly DateTimeOffset Now = new(2026, 11, 23, 12, 0, 0, TimeSpan.Zero);

        private readonly FakeStaffRepository staff = new();
        private readonly FakePasswordHasher hasher = new();
        private readonly FakeAuthStore store = new();
        private readonly FakeTokenIssuer issuer = new();
        private readonly FakeTokenTools tokenTools = new();
        private readonly IOptions<JwtSettings> settings = Options.Create(new JwtSettings { AccessTokenMinutes = 15, RefreshTokenHours = 8 });

        // A staff member whose password is "secret".
        private StaffMember AddAnna()
        {
            var anna = new StaffMember { Id = Guid.NewGuid(), Email = "anna@test.dk", PasswordHash = "hashed-secret", Role = StaffRole.Admin };
            staff.Staff.Add(anna);
            return anna;
        }

        private LoginUseCase Login() =>
            new(staff, store, store, store, hasher, hasher, issuer, new FixedTimeProvider(Now), settings);

        private RefreshTokensUseCase Refresh() =>
            new(store, store, store, store, staff, tokenTools, issuer, new FixedTimeProvider(Now));

        // An active login for anna with one unused refresh token whose raw value is "token".
        private (StaffLogin login, RefreshToken token) AddSession(StaffMember owner)
        {
            var login = new StaffLogin { StaffId = owner.Id, CreatedAt = Now.AddHours(-1), ExpiresAt = Now.AddHours(7) };
            var token = new RefreshToken { LoginId = login.Id, TokenHash = "hash(token)", CreatedAt = Now.AddHours(-1), ExpiresAt = login.ExpiresAt };
            store.Logins.Add(login);
            store.RefreshTokens.Add(token);
            return (login, token);
        }

        // ---------- Login ----------

        // Create a login and issue tokens after a correct password so the staff client can
        // authenticate.
        [Fact]
        public async Task Login_with_correct_password_creates_a_login_and_issues_tokens()
        {
            var anna = AddAnna();

            var result = await Login().ExecuteAsync(new LoginCommand("anna@test.dk", "secret"), Ct);

            Assert.True(result.IsSuccess);
            var login = Assert.Single(store.Logins);
            Assert.Equal(anna.Id, login.StaffId);
            Assert.Equal(Now, login.CreatedAt);
            Assert.Equal(Now.AddHours(8), login.ExpiresAt);    // RefreshTokenHours
            Assert.Same(anna, issuer.IssuedFor);
            Assert.Same(login, issuer.IssuedForLogin);
        }

        // Normalize the email before lookup so casing and spaces do not prevent login.
        [Fact]
        public async Task Login_normalises_the_email()
        {
            AddAnna();

            var result = await Login().ExecuteAsync(new LoginCommand("  ANNA@Test.DK ", "secret"), Ct);

            Assert.True(result.IsSuccess);
        }

        // Return Unauthorized and count the wrong attempt so repeated failures can trigger lockout.
        [Fact]
        public async Task Login_with_wrong_password_is_Unauthorized_and_counts_the_attempt()
        {
            AddAnna();

            var result = await Login().ExecuteAsync(new LoginCommand("anna@test.dk", "wrong"), Ct);

            Assert.True(result.HasError<UnauthorizedError>());
            Assert.Equal(1, Assert.Single(store.Lockouts).FailedAttempts);
            Assert.Empty(store.Logins);
        }

        // Perform a dummy check and return the same error for unknown email so the response reveals
        // less about account existence.
        [Fact]
        public async Task Login_with_unknown_email_gives_the_same_error_and_still_runs_a_dummy_check()
        {
            AddAnna();

            var unknown = await Login().ExecuteAsync(new LoginCommand("nobody@test.dk", "secret"), Ct);
            var wrongPassword = await Login().ExecuteAsync(new LoginCommand("anna@test.dk", "wrong"), Ct);

            // Same message, so the response doesn't reveal which e-mails exist.
            Assert.True(unknown.HasError<UnauthorizedError>());
            Assert.Equal(wrongPassword.Errors[0].Message, unknown.Errors[0].Message);
            // The dummy hash check keeps the response time the same as for a real user.
            Assert.True(hasher.DummyWasCalled);
        }

        // Lock the email on the fifth failure for 15 minutes so repeated password guessing is
        // slowed.
        [Fact]
        public async Task Fifth_failed_attempt_locks_the_email_for_15_minutes()
        {
            AddAnna();
            var useCase = Login();

            for (var i = 0; i < 5; i++)
                await useCase.ExecuteAsync(new LoginCommand("anna@test.dk", "wrong"), Ct);

            var lockout = Assert.Single(store.Lockouts);
            Assert.Equal(Now.AddMinutes(15), lockout.LockedUntil);
            Assert.Equal(0, lockout.FailedAttempts);   // counter restarts after locking
        }

        // Return TooManyRequests during lockout even for a correct password so the waiting period
        // is enforced.
        [Fact]
        public async Task Locked_email_is_TooManyRequests_even_with_the_correct_password()
        {
            AddAnna();
            store.Lockouts.Add(new LoginLockout { Email = "anna@test.dk", LockedUntil = Now.AddMinutes(10) });

            var result = await Login().ExecuteAsync(new LoginCommand("anna@test.dk", "secret"), Ct);

            var error = Assert.Single(result.Errors.OfType<TooManyRequestsError>());
            Assert.Equal(15 * 60, error.RetryAfterSeconds);
            Assert.Empty(store.Logins);
        }

        // Clear an expired lock after a valid login so the old lock does not carry forward.
        [Fact]
        public async Task Expired_lock_lets_the_user_in_and_clears_the_lock()
        {
            AddAnna();
            var lockout = new LoginLockout { Email = "anna@test.dk", FailedAttempts = 2, LockedUntil = Now.AddMinutes(-1) };
            store.Lockouts.Add(lockout);

            var result = await Login().ExecuteAsync(new LoginCommand("anna@test.dk", "secret"), Ct);

            Assert.True(result.IsSuccess);
            Assert.Null(lockout.LockedUntil);
            Assert.Equal(0, lockout.FailedAttempts);
        }

        // ---------- Refresh ----------

        // Mark the valid refresh token as used and issue a new pair so the old token cannot be
        // reused.
        [Fact]
        public async Task Refresh_with_valid_token_marks_it_used_and_issues_new_tokens()
        {
            var anna = AddAnna();
            var (login, token) = AddSession(anna);

            var result = await Refresh().ExecuteAsync(new RefreshTokenCommand("token"), Ct);

            Assert.True(result.IsSuccess);
            Assert.Equal(Now, token.UsedAt);
            Assert.Same(login, issuer.IssuedForLogin);   // same login (sid), new token pair
        }

        // Reject an unknown refresh token so only recorded credentials can renew access.
        [Fact]
        public async Task Refresh_with_unknown_token_is_Unauthorized()
        {
            AddSession(AddAnna());

            var result = await Refresh().ExecuteAsync(new RefreshTokenCommand("made-up"), Ct);

            Assert.True(result.HasError<UnauthorizedError>());
            Assert.Null(issuer.IssuedFor);
        }

        // Revoke the login when a refresh token is reused so potentially compromised credentials
        // cannot continue the session.
        [Fact]
        public async Task Reusing_a_refresh_token_revokes_the_whole_login()
        {
            var (login, token) = AddSession(AddAnna());
            token.UsedAt = Now.AddMinutes(-5);   // already used once: someone replayed it

            var result = await Refresh().ExecuteAsync(new RefreshTokenCommand("token"), Ct);

            Assert.True(result.HasError<UnauthorizedError>());
            Assert.Equal(Now, login.RevokedAt);
            Assert.Equal(1, store.LoginUpdates);
        }

        // Reject refresh for a revoked login so logout cannot be undone with an old token.
        [Fact]
        public async Task Refresh_on_a_revoked_login_is_Unauthorized()
        {
            var (login, _) = AddSession(AddAnna());
            login.RevokedAt = Now.AddMinutes(-1);

            var result = await Refresh().ExecuteAsync(new RefreshTokenCommand("token"), Ct);

            Assert.True(result.HasError<UnauthorizedError>());
        }

        // Reject refresh once the eight-hour login has expired so rotation cannot extend it
        // indefinitely.
        [Fact]
        public async Task Refresh_after_the_8_hour_login_has_expired_is_Unauthorized()
        {
            var anna = AddAnna();
            var login = new StaffLogin { StaffId = anna.Id, CreatedAt = Now.AddHours(-9), ExpiresAt = Now.AddHours(-1) };
            store.Logins.Add(login);
            store.RefreshTokens.Add(new RefreshToken { LoginId = login.Id, TokenHash = "hash(token)", ExpiresAt = login.ExpiresAt });

            var result = await Refresh().ExecuteAsync(new RefreshTokenCommand("token"), Ct);

            Assert.True(result.HasError<UnauthorizedError>());
        }

        // Reject refresh for deleted staff so a removed account loses ongoing access.
        [Fact]
        public async Task Refresh_for_a_deleted_staff_member_is_Unauthorized()
        {
            var anna = AddAnna();
            AddSession(anna);
            staff.Staff.Remove(anna);

            var result = await Refresh().ExecuteAsync(new RefreshTokenCommand("token"), Ct);

            Assert.True(result.HasError<UnauthorizedError>());
        }

        // ---------- Logout ----------

        // Revoke the login on logout so its refresh tokens can no longer renew access.
        [Fact]
        public async Task Logout_revokes_the_login()
        {
            var (login, _) = AddSession(AddAnna());
            var useCase = new LogoutUseCase(store, store, new FixedTimeProvider(Now));

            var result = await useCase.ExecuteAsync(new LogoutCommand(login.Id), Ct);

            Assert.True(result.IsSuccess);
            Assert.Equal(Now, login.RevokedAt);
        }

        // Keep the original revocation time on repeated logout so retries do not change the result.
        [Fact]
        public async Task Logout_twice_is_fine_and_keeps_the_first_revoke_time()
        {
            var (login, _) = AddSession(AddAnna());
            var earlier = Now.AddMinutes(-30);
            login.RevokedAt = earlier;
            var useCase = new LogoutUseCase(store, store, new FixedTimeProvider(Now));

            var result = await useCase.ExecuteAsync(new LogoutCommand(login.Id), Ct);

            Assert.True(result.IsSuccess);
            Assert.Equal(earlier, login.RevokedAt);
            Assert.Equal(0, store.LoginUpdates);
        }

        // Succeed for an unknown login so logout can safely be retried.
        [Fact]
        public async Task Logout_with_unknown_login_is_still_Ok()
        {
            var useCase = new LogoutUseCase(store, store, new FixedTimeProvider(Now));

            var result = await useCase.ExecuteAsync(new LogoutCommand(Guid.NewGuid()), Ct);

            Assert.True(result.IsSuccess);
        }

        // ---------- Changing a password ends every login ----------

        private const string NewPassword = "Gr0nneBlade!Skov2026";   // meets the password policy

        private SetStaffPasswordUseCase SetPassword() =>
            new(staff, staff, hasher, hasher, store, new FixedTimeProvider(Now));

        // Revoke all of the user's logins when they change their password so sessions issued under
        // the old password are retired.
        [Fact]
        public async Task Changing_your_own_password_revokes_all_your_logins()
        {
            var anna = AddAnna();
            var (phone, _) = AddSession(anna);
            var (laptop, _) = AddSession(anna);

            var result = await SetPassword().SetPasswordAsync(new SetStaffPasswordCommand(anna.Id, anna.Id, "secret", NewPassword), Ct);

            Assert.True(result.IsSuccess);
            Assert.Equal("hashed-" + NewPassword, anna.PasswordHash);
            Assert.Equal(Now, phone.RevokedAt);
            Assert.Equal(Now, laptop.RevokedAt);
        }

        // Reject an old refresh token after a password change so the retired login cannot resume.
        [Fact]
        public async Task After_a_password_change_the_old_refresh_token_no_longer_works()
        {
            var anna = AddAnna();
            AddSession(anna);   // refresh token "token"

            await SetPassword().SetPasswordAsync(new SetStaffPasswordCommand(anna.Id, anna.Id, "secret", NewPassword), Ct);
            var refresh = await Refresh().ExecuteAsync(new RefreshTokenCommand("token"), Ct);

            Assert.True(refresh.HasError<UnauthorizedError>());
        }

        // Revoke only the reset account's logins so other staff stay signed in.
        [Fact]
        public async Task Admin_resetting_someone_else_revokes_only_that_persons_logins()
        {
            var anna = AddAnna();
            var bo = new StaffMember { Id = Guid.NewGuid(), Email = "bo@test.dk", PasswordHash = "hashed-x", Role = StaffRole.Admin };
            staff.Staff.Add(bo);
            var (annasLogin, _) = AddSession(anna);
            var (bosLogin, _) = AddSession(bo);

            // Anna resets Bo's password (no current password needed for someone else).
            var result = await SetPassword().SetPasswordAsync(new SetStaffPasswordCommand(bo.Id, anna.Id, null, NewPassword), Ct);

            Assert.True(result.IsSuccess);
            Assert.Equal(Now, bosLogin.RevokedAt);
            Assert.Null(annasLogin.RevokedAt);
        }

        // Keep credentials and logins intact after a wrong current password so the failed change
        // has no side effects.
        [Fact]
        public async Task Wrong_current_password_changes_nothing_and_keeps_the_logins()
        {
            var anna = AddAnna();
            var (login, _) = AddSession(anna);

            var result = await SetPassword().SetPasswordAsync(new SetStaffPasswordCommand(anna.Id, anna.Id, "wrong", NewPassword), Ct);

            Assert.True(result.HasError<BusinessRuleError>());
            Assert.Equal("hashed-secret", anna.PasswordHash);
            Assert.Null(login.RevokedAt);
        }

        // ---------- TokenIssuer ----------

        // Return a 15-minute access token and the raw refresh token so the client can renew
        // short-lived access.
        [Fact]
        public async Task TokenIssuer_returns_a_15_minute_access_token_and_the_raw_refresh_token()
        {
            var anna = AddAnna();
            var login = new StaffLogin { StaffId = anna.Id, CreatedAt = Now, ExpiresAt = Now.AddHours(8) };
            var tokenIssuer = new TokenIssuer(tokenTools, tokenTools, tokenTools, store, new FixedTimeProvider(Now), settings);

            var tokens = await tokenIssuer.IssueAsync(anna, login, Ct);

            Assert.Equal($"jwt-{anna.Id}-{login.Id}", tokens.AccessToken);
            Assert.Equal(Now.AddMinutes(15), tokens.AccessTokenExpiresAt);
            Assert.Equal("raw-refresh-token", tokens.RefreshToken);
            Assert.Equal(login.ExpiresAt, tokens.RefreshTokenExpiresAt);
        }

        // Persist only the refresh token hash so storage does not hold a reusable credential.
        [Fact]
        public async Task TokenIssuer_stores_only_the_hash_of_the_refresh_token()
        {
            var anna = AddAnna();
            var login = new StaffLogin { StaffId = anna.Id, CreatedAt = Now, ExpiresAt = Now.AddHours(8) };
            var tokenIssuer = new TokenIssuer(tokenTools, tokenTools, tokenTools, store, new FixedTimeProvider(Now), settings);

            await tokenIssuer.IssueAsync(anna, login, Ct);

            var stored = Assert.Single(store.RefreshTokens);
            Assert.Equal("hash(raw-refresh-token)", stored.TokenHash);
            Assert.Equal(login.Id, stored.LoginId);
            Assert.Equal(login.ExpiresAt, stored.ExpiresAt);   // can't outlive the login
            Assert.Null(stored.UsedAt);
        }
    }
}
