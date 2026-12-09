using Domain.Entities;
using Domain.Entities.AuthEntities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Database.Configurations
{
    public sealed class StaffLoginConfiguration : IEntityTypeConfiguration<StaffLogin>
    {
        public void Configure(EntityTypeBuilder<StaffLogin> b)
        {
            b.ToTable("StaffLogins");
            b.HasKey(l => l.Id);
            b.Property(l => l.Id).ValueGeneratedNever();
            b.Property(l => l.CreatedAt).IsRequired();
            b.Property(l => l.ExpiresAt).IsRequired();

            b.HasOne<StaffMember>().WithMany().HasForeignKey(l => l.StaffId).OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(l => l.StaffId);
        }
    }
}