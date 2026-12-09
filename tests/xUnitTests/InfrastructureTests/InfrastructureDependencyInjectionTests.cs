using Application;
using Application.Auth;                                   // JwtSettings
using Application.OutBoundPort.AuthRepository.Lockouts;
using Application.OutBoundPort.AuthRepository.Logins;
using Application.OutBoundPort.AuthRepository.RefreshToken;
using Application.OutBoundPort.AuthRepository.Tokens;
using Application.OutBoundPort.IPasswordHash;
using Application.OutBoundPort.IStaffRepository;
using Application.OutBoundPort.IUserRepository;
using Infrastructure;                                     // AddInfrastructure
using Infrastructure.Adapters.Auth;                       // the auth storage adapters
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NicknamePorts = Application.OutBoundPort.INicknameWordRepository;

namespace xUnitTests.InfrastructureTests
{
    // Checks that every outbound port Infrastructure promises actually has an adapter behind it.
    // This is the kind of mistake that otherwise only shows up when the Host starts.
    public class InfrastructureDependencyInjectionTests
    {
        private static IConfiguration Config(bool withConnectionString = true)
        {
            var values = new Dictionary<string, string?>
            {
                ["JwtSettings:Secret"] = "unit-test-secret-that-is-longer-than-32-bytes!",
                ["JwtSettings:Issuer"] = "okolariet-api",
                ["JwtSettings:Audience"] = "okolariet-web",
                ["JwtSettings:AccessTokenMinutes"] = "15",
            };
            if (withConnectionString)
                values["ConnectionStrings:okolariet"] = "Server=unused;Database=unused;TrustServerCertificate=True";

            return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        }

        // ValidateOnBuild fails here if any registered adapter is missing one of its own dependencies.
        private static ServiceProvider Build() =>
            new ServiceCollection()
                .AddApplication()
                .AddInfrastructure(Config())
                .AddLogging()
                .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        // Resolve each listed port through dependency injection so missing adapter registrations
        // are caught before startup.
        [Theory]
        [InlineData(typeof(IHash))]
        [InlineData(typeof(IVerify))]
        [InlineData(typeof(IVerifyDummy))]
        [InlineData(typeof(IJwtTokenGenerator))]
        [InlineData(typeof(IGenerateRefreshToken))]
        [InlineData(typeof(IHashToken))]
        [InlineData(typeof(IGetByEmailAsync))]
        [InlineData(typeof(IGetLoginLockoutAsync))]
        [InlineData(typeof(ISaveLoginLockoutAsync))]
        [InlineData(typeof(IAddLoginAsync))]
        [InlineData(typeof(IGetLoginByIdAsync))]
        [InlineData(typeof(IUpdateLoginAsync))]
        [InlineData(typeof(IRevokeAllLoginsForStaffAsync))]
        [InlineData(typeof(IAddRefreshTokenAsync))]
        [InlineData(typeof(IGetRefreshTokenByHashAsync))]
        [InlineData(typeof(IUpdateRefreshTokenAsync))]
        [InlineData(typeof(NicknamePorts.IAddAsync))]
        [InlineData(typeof(NicknamePorts.IExistsAsync))]
        [InlineData(typeof(NicknamePorts.IGetAsync))]
        [InlineData(typeof(NicknamePorts.IRemoveAsync))]
        [InlineData(typeof(NicknamePorts.ICountActiveAsync))]
        [InlineData(typeof(ICreateUserAsync))]   // saving a highscore (POST /users)
        public void Port_has_an_adapter(Type port)
        {
            using var provider = Build();
            using var scope = provider.CreateScope();

            Assert.NotNull(scope.ServiceProvider.GetRequiredService(port));
        }

        // Check that auth storage uses scoped database adapters so login records can survive
        // application restarts.
        [Fact]
        public void Auth_storage_is_in_the_database_not_in_memory()
        {
            // Logins, refresh tokens and lockouts must survive a restart of the Host, so they are EF adapters
            // (scoped, like the DbContext they use), one per port.
            using var provider = Build();
            using var scope = provider.CreateScope();

            Assert.IsType<AddLoginAdapter>(scope.ServiceProvider.GetRequiredService<IAddLoginAsync>());
            Assert.IsType<GetLoginByIdAdapter>(scope.ServiceProvider.GetRequiredService<IGetLoginByIdAsync>());
            Assert.IsType<RevokeAllLoginsForStaffAdapter>(scope.ServiceProvider.GetRequiredService<IRevokeAllLoginsForStaffAsync>());
            Assert.IsType<AddRefreshTokenAdapter>(scope.ServiceProvider.GetRequiredService<IAddRefreshTokenAsync>());
            Assert.IsType<GetRefreshTokenByHashAdapter>(scope.ServiceProvider.GetRequiredService<IGetRefreshTokenByHashAsync>());
            Assert.IsType<SaveLoginLockoutAdapter>(scope.ServiceProvider.GetRequiredService<ISaveLoginLockoutAsync>());
        }

        // Load JWT settings from configuration so the deployed application uses its configured
        // identity settings.
        [Fact]
        public void JwtSettings_are_read_from_configuration()
        {
            using var provider = Build();

            var settings = provider.GetRequiredService<IOptions<JwtSettings>>().Value;

            Assert.Equal("okolariet-api", settings.Issuer);
            Assert.Equal("okolariet-web", settings.Audience);
            Assert.Equal(15, settings.AccessTokenMinutes);
        }

        // Fail with a clear error when the connection string is missing so a broken host is easier
        // to diagnose.
        [Fact]
        public void Missing_connection_string_stops_startup_with_a_clear_message()
        {
            var ex = Assert.Throws<InvalidOperationException>(() =>
                new ServiceCollection().AddInfrastructure(Config(withConnectionString: false)));

            Assert.Contains("okolariet", ex.Message, StringComparison.OrdinalIgnoreCase);
        }
    }
}
