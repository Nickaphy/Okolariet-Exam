using Domain.Entities.AuthEntities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Database.Configurations
{
    public sealed class LoginLockoutConfiguration : IEntityTypeConfiguration<LoginLockout>
    {
        public void Configure(EntityTypeBuilder<LoginLockout> b)
        {
            b.ToTable("LoginLockouts");

            // No Id: the normalised e-mail is the primary key.
            b.HasKey(l => l.Email);
            b.Property(l => l.Email).HasMaxLength(254).ValueGeneratedNever();
            b.Property(l => l.FailedAttempts).IsRequired();
        }
    }
}