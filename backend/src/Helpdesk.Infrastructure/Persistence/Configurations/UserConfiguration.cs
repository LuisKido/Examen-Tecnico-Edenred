using Helpdesk.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Helpdesk.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(u => u.Id);

        builder.Property(u => u.Email).IsRequired().HasMaxLength(256);
        builder.Property(u => u.DisplayName).IsRequired().HasMaxLength(150);

        builder.HasIndex(u => u.Email).IsUnique();

        // Relación por email (CreatedBy almacena el email del usuario).
        // No se modela como FK dura en el ejercicio práctico para mantener el
        // CreatedBy desacoplado (stub de auth); el modelo formal con FK está en /db.
    }
}
