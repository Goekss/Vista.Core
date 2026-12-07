using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vista.Core.Models;

namespace Vista.Core.Data.Configurations;

public class VikaAktionConfiguration : IEntityTypeConfiguration<VikaAktion>
{
    public void Configure(EntityTypeBuilder<VikaAktion> builder)
    {
        builder.Property(x => x.Typ).IsRequired().HasMaxLength(100);
        builder.Property(x => x.Beschreibung).IsRequired().HasMaxLength(500);
        builder.Property(x => x.ParameterJson).IsRequired();
        builder.Property(x => x.VorgeschlagenVon).HasMaxLength(450);
        builder.Property(x => x.EntschiedenVon).HasMaxLength(450);
        builder.Property(x => x.Ergebnis).HasMaxLength(2000);
        builder.Property(x => x.Fehler).HasMaxLength(2000);

        builder.HasIndex(x => new { x.MandantId, x.Status, x.VorgeschlagenAm });
    }
}
