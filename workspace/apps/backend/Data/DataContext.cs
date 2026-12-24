using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Workspace.Backend.Models;

namespace Workspace.Backend.Data
{
  public class DataContext : IdentityDbContext
  {
    public DataContext(DbContextOptions<DataContext> options) : base(options)
    {
    }

    public DbSet<Competition> Competitions => Set<Competition>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<CompetitionParticipant> CompetitionParticipants => Set<CompetitionParticipant>();
    public DbSet<LanguageExam> LanguageExams => Set<LanguageExam>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<Teacher> Teachers => Set<Teacher>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
      base.OnModelCreating(modelBuilder);

      modelBuilder.Entity<Competition>()
        .OwnsOne(c => c.Result, r =>
        {
          r.Property(p => p.Position);
          r.Property(p => p.SpecialPrize);
          r.Property(p => p.Compliment);
          r.Property(p => p.NextRound);
        });

      modelBuilder.Entity<CompetitionParticipant>(entity =>
      {
        entity.HasKey(cp => new { cp.CompetitionId, cp.StudentId });

        entity.HasOne(cp => cp.Competition)
          .WithMany(c => c.CompetitionParticipants)
          .HasForeignKey(cp => cp.CompetitionId)
          .OnDelete(DeleteBehavior.Cascade);

        entity.HasOne(cp => cp.Student)
          .WithMany(s => s.CompetitionParticipants)
          .HasForeignKey(cp => cp.StudentId)
          .OnDelete(DeleteBehavior.Cascade);

        entity.Property(cp => cp.ClassLetter)
          .IsRequired()
          .HasMaxLength(1);
          
        entity.Property(cp => cp.CreatedAt)
          .IsRequired()
          .HasDefaultValueSql("NOW() AT TIME ZONE 'UTC'");
      });

      modelBuilder.Entity<Competition>()
        .HasOne(c => c.Creator)
        .WithMany()
        .HasForeignKey(c => c.CreatorId)
        .OnDelete(DeleteBehavior.Restrict);

      modelBuilder.Entity<LanguageExam>(entity =>
      {
        entity.HasOne(e => e.Student)
          .WithMany(s => s.LanguageExams)
          .HasForeignKey(e => e.StudentId)
          .OnDelete(DeleteBehavior.Cascade);

        entity.HasOne(e => e.Creator)
          .WithMany()
          .HasForeignKey(e => e.CreatorId)
          .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(e => e.Teacher)
          .WithMany(t => t.LanguageExams)
          .HasForeignKey(e => e.TeacherId)
          .OnDelete(DeleteBehavior.Restrict);

        entity.Property(e => e.CreatedAt)
          .IsRequired()
          .HasDefaultValueSql("NOW() AT TIME ZONE 'UTC'");
      });

      // Subjects and teachers are never deleted, only archived: the join rows go only with the competition.
      modelBuilder.Entity<Competition>()
        .HasMany(c => c.Subjects)
        .WithMany(s => s.Competitions)
        .UsingEntity(j => j.ToTable("CompetitionSubjects"));

      modelBuilder.Entity<Competition>()
        .HasMany(c => c.Teachers)
        .WithMany(t => t.Competitions)
        .UsingEntity(j => j.ToTable("CompetitionTeachers"));

      modelBuilder.Entity<Subject>().Property(s => s.Name).IsRequired().HasMaxLength(ReferenceItemRules.MaxNameLength);
      modelBuilder.Entity<Teacher>().Property(t => t.Name).IsRequired().HasMaxLength(ReferenceItemRules.MaxNameLength);

      modelBuilder.Entity<Competition>()
        .Property(c => c.Forms)
        .HasConversion(
          v => string.Join(',', v),
          v => v.Split(',', StringSplitOptions.RemoveEmptyEntries),
          new ValueComparer<string[]>(
            (c1, c2) => c1 != null && c2 != null && c1.SequenceEqual(c2),
            c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v.GetHashCode())),
            c => c.ToArray()
          )
        );
    }
  }
}
