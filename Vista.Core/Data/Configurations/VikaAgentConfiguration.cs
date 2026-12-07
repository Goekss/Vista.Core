using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vista.Core.Models;

namespace Vista.Core.Data.Configurations;

public class KanbanAufgabeConfiguration : IEntityTypeConfiguration<KanbanAufgabe>
{
    public void Configure(EntityTypeBuilder<KanbanAufgabe> builder)
    {
        builder.Property(x => x.Titel).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Beschreibung).HasMaxLength(4000);
        builder.Property(x => x.Spalte).IsRequired().HasMaxLength(50);
        builder.Property(x => x.ZugewiesenAnId).HasMaxLength(450);

        builder.HasOne(x => x.Projekt)
            .WithMany()
            .HasForeignKey(x => x.ProjektId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.ZugewiesenAn)
            .WithMany()
            .HasForeignKey(x => x.ZugewiesenAnId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(x => new { x.ProjektId, x.Spalte, x.Position });
    }
}

public class ErinnerungConfiguration : IEntityTypeConfiguration<Erinnerung>
{
    public void Configure(EntityTypeBuilder<Erinnerung> builder)
    {
        builder.Property(x => x.Titel).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Beschreibung).HasMaxLength(2000);
        builder.Property(x => x.EmpfaengerEmail).HasMaxLength(256);
        builder.Property(x => x.BenutzerId).HasMaxLength(450);
        builder.Property(x => x.Fehler).HasMaxLength(2000);

        builder.HasIndex(x => new { x.MandantId, x.IstErledigt, x.FaelligAm });
    }
}

public class TerminConfiguration : IEntityTypeConfiguration<Termin>
{
    public void Configure(EntityTypeBuilder<Termin> builder)
    {
        builder.Property(x => x.Titel).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Beschreibung).HasMaxLength(4000);
        builder.Property(x => x.Ort).HasMaxLength(300);
        builder.Property(x => x.Teilnehmer).HasMaxLength(1000);
        builder.Property(x => x.OrganisatorId).HasMaxLength(450);

        builder.HasIndex(x => new { x.MandantId, x.StartAm });
    }
}
