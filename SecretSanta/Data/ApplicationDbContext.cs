using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SecretSanta.Models;

namespace SecretSanta.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Event> Events { get; set; } = null!;
    public DbSet<Participant> Participants { get; set; } = null!;

    public DbSet<Assignment> Assignments { get; set; } = null!;
    public DbSet<WishlistItem> WishlistItems { get; set; } = null!;
    public DbSet<ParticipantInvitation> ParticipantInvitations { get; set; } = null!;
    public DbSet<ParticipantExclusion> ParticipantExclusions { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Event>()
        .HasOne(e => e.Creator)
        .WithMany()
        .HasForeignKey(e => e.CreatorId)
        .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ParticipantExclusion>(exclusion =>
        {
            exclusion.HasKey(x => new { x.FirstParticipantId, x.SecondParticipantId });

            exclusion.ToTable(t => t.HasCheckConstraint(
                "CK_ParticipantExclusions_Order",
                "[FirstParticipantId] < [SecondParticipantId]"));

            exclusion.HasOne(x => x.Event)
                .WithMany()
                .HasForeignKey(x => x.EventId)
                .OnDelete(DeleteBehavior.Cascade);

            exclusion.HasOne(x => x.FirstParticipant)
                .WithMany()
                .HasForeignKey(x => x.FirstParticipantId)
                .OnDelete(DeleteBehavior.Restrict);

            exclusion.HasOne(x => x.SecondParticipant)
                .WithMany()
                .HasForeignKey(x => x.SecondParticipantId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Participant>()
        .HasIndex(p => new { p.EventId, p.Email })
        .IsUnique();

        builder.Entity<Assignment>()
        .HasOne(a => a.Giver)
        .WithMany()
        .HasForeignKey(a => a.GiverId)
        .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Assignment>()
        .HasOne(a => a.Receiver)
        .WithMany()
        .HasForeignKey(a => a.ReceiverId)
        .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Assignment>()
        .HasIndex(a => new { a.EventId, a.Round, a.GiverId })
        .IsUnique();

        builder.Entity<Assignment>()
        .HasIndex(a => new { a.EventId, a.Round, a.ReceiverId })
        .IsUnique();

        builder.Entity<WishlistItem>()
            .HasOne(w => w.Participant)
            .WithMany(p => p.WishlistItems)
            .HasForeignKey(w => w.ParticipantId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ParticipantInvitation>()
            .HasOne(i => i.Participant)
            .WithMany()
            .HasForeignKey(i => i.ParticipantId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ParticipantInvitation>()
            .HasIndex(i => i.TokenHash)
            .IsUnique();

        builder.Entity<ParticipantInvitation>()
            .Property(i => i.TokenHash)
            .HasMaxLength(64)
            .IsRequired();

    }

}