using GreensLocalPartyWebsite.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using GreensLocalPartyWebsite.Areas.Identity.Data;

namespace GreensLocalPartyWebsite.Data;

public sealed class GreensLocalPartyWebsiteContext : IdentityDbContext<GreensLocalPartyWebsiteUser>
{
    public GreensLocalPartyWebsiteContext(DbContextOptions<GreensLocalPartyWebsiteContext> options)
        : base(options)
    {
    }

    public DbSet<Event> Events => Set<Event>();
    public DbSet<News> News => Set<News>();
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<Candidate> Candidates => Set<Candidate>();
    public DbSet<Election> Elections => Set<Election>();
    public DbSet<ElectionResult> ElectionResults => Set<ElectionResult>();
    public DbSet<CommitteeMember> CommitteeMembers => Set<CommitteeMember>();
    public DbSet<CandidateNominationDetails> CandidateNominationDetails => Set<CandidateNominationDetails>();
    public DbSet<CandidateNominationInvitation> CandidateNominationInvitations => Set<CandidateNominationInvitation>();
    public DbSet<CandidateNominationOrganiserDetails> CandidateNominationOrganiserDetails => Set<CandidateNominationOrganiserDetails>();
    public DbSet<CandidateNominationPack> CandidateNominationPacks => Set<CandidateNominationPack>();
    public DbSet<NominationCentralDetails> NominationCentralDetails => Set<NominationCentralDetails>();
    public DbSet<Ward> Wards => Set<Ward>();
    public DbSet<PostcodeWard> PostcodeWards => Set<PostcodeWard>();
    public DbSet<SiteContent> SiteContents => Set<SiteContent>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Candidate>()
            .HasOne<GreensLocalPartyWebsiteUser>()
            .WithMany()
            .HasForeignKey(c => c.UserId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Candidate>()
            .HasOne(c => c.Election)
            .WithMany(e => e.Candidates)
            .HasForeignKey(c => c.ElectionId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ElectionResult>()
            .HasOne(r => r.Election)
            .WithMany(e => e.Results)
            .HasForeignKey(r => r.ElectionId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<CandidateNominationDetails>()
            .HasOne(d => d.Candidate)
            .WithOne()
            .HasForeignKey<CandidateNominationDetails>(d => d.CandidateId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Entity<CandidateNominationDetails>().HasIndex(d => d.CandidateId).IsUnique();

        builder.Entity<CandidateNominationInvitation>()
            .HasOne(i => i.Candidate)
            .WithMany()
            .HasForeignKey(i => i.CandidateId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Entity<CandidateNominationInvitation>().HasIndex(i => i.TokenHash).IsUnique();

        builder.Entity<CandidateNominationOrganiserDetails>()
            .HasOne(d => d.Candidate)
            .WithOne()
            .HasForeignKey<CandidateNominationOrganiserDetails>(d => d.CandidateId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Entity<CandidateNominationOrganiserDetails>().HasIndex(d => d.CandidateId).IsUnique();

        builder.Entity<CandidateNominationPack>()
            .HasOne(p => p.Candidate)
            .WithMany()
            .HasForeignKey(p => p.CandidateId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Entity<CandidateNominationPack>()
            .HasOne(p => p.Election)
            .WithMany()
            .HasForeignKey(p => p.ElectionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Ward>().HasIndex(w => w.Code).IsUnique();
        builder.Entity<PostcodeWard>().HasIndex(p => p.Postcode).IsUnique();
        builder.Entity<PostcodeWard>()
            .HasOne(p => p.Ward)
            .WithMany()
            .HasForeignKey(p => p.WardId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<SiteContent>()
            .HasIndex(content => content.Key)
            .IsUnique();
    }
}
