using Application.Commands.StaffCommands;
using Application.InBoundPort.StaffUseCases;
using Application.OutBoundPort.StaffRepository;
using Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Database.SeedData
{
    // Creates the first admin when Staff is empty, using SeedAdmin__Email and SeedAdmin__Password from .env.
    // Goes through CreateStaffUseCase, so it gets the same normalisation, password policy and hashing.
    public sealed class StaffSeeder(IAnyAsync anyStaff, ICreateStaffUseCase createStaff, ILogger<StaffSeeder> logger)
    {
        public async Task SeedAsync(string? email, string? password, CancellationToken ct = default)
        {
            if (await anyStaff.AnyAsync(ct))
                return;

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                throw new InvalidOperationException(
                    "No staff members exist and SeedAdmin__Email / SeedAdmin__Password are missing in .env, so nobody could log in.");

            var result = await createStaff.CreateAsync(new CreateStaffCommand(email, password, StaffRole.Admin), ct);
            if (result.IsFailed)
                throw new InvalidOperationException(
                    "Could not create the first admin from .env: " + string.Join(" ", result.Errors.Select(e => e.Message)));

            logger.LogInformation("Created the first admin from SeedAdmin settings.");
        }
    }
}