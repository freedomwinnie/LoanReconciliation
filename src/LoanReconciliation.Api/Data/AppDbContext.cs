using LoanReconciliation.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace LoanReconciliation.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<ReconciliationException> Exceptions => Set<ReconciliationException>();
    public DbSet<AuditRecord> AuditRecords => Set<AuditRecord>();
    //new table - ExceptionNote
    public DbSet<ExceptionNote> ExceptionNotes => Set<ExceptionNote>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var utcConverter = new ValueConverter<DateTime, DateTime>(
            v => v,
            v => DateTime.SpecifyKind(v, DateTimeKind.Utc)
        );

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(u => u.Id);
            entity.Property(u => u.Username).HasMaxLength(50);
            entity.HasIndex(u => u.Username).IsUnique();
            entity.Property(u => u.Role).HasConversion<string>();
            entity.HasData(new User
            {
                Id = 1,
                Username = "Admin1",
                PasswordHash = "AQAAAAEAAYagAAAAEBVanyhqG+LdG2Za505wBQnz3P96j/YZgZupXbdCo8L1nGLG8Nteu0QNchHt7Hz34g==",
                Role = Role.Admin,
            });
            entity.HasData(new User
            {
                Id = 2,
                Username = "User1",
                PasswordHash = "AQAAAAEAAYagAAAAEG7CjOa8WxGSyiy9XunP7dTHFqZTXmFFrKSpHQu+yYObSykebnftt+RaV7R+uk1Mww==",
                Role = Role.User,
            });
        });

        modelBuilder.Entity<ExceptionNote>(entity =>
        {
            entity.HasKey(e => e.Id);
            // One Exception can have many Notes
            entity.HasOne<ReconciliationException>().
            WithMany().
            HasForeignKey(e => e.ExceptionId);

            entity.Property(e => e.Note).HasMaxLength(1000);
            entity.Property(e => e.CreatedAtUtc).HasConversion(utcConverter);
            entity.Property(e => e.LastModifiedAtUtc).HasConversion(utcConverter);


            entity.HasData(new ExceptionNote
            {
                Id = 1,
                ExceptionId = 2,
                Note = "This is a testing note.",
                CreatedAtUtc = new DateTime(2026, 12, 24, 10, 0, 0, DateTimeKind.Utc),
                Author = "system"
            });
        });

        modelBuilder.Entity<AuditRecord>(entity =>
        {
            entity.HasKey(a => a.Id);

            entity.Property(a => a.Action).HasConversion<string>().HasMaxLength(20);
            entity.Property(a => a.Note).HasMaxLength(1000);
            entity.Property(a => a.CreatedAtUtc).HasConversion(utcConverter);

            entity.HasOne<ReconciliationException>()
            .WithMany()
            .HasForeignKey(a => a.ExceptionId)
            .OnDelete(DeleteBehavior.Restrict);

            entity.HasData(new AuditRecord
            {
                Id = 1,
                ExceptionId = 3,
                Action = AuditAction.Resolved,
                Note = "Reported balance included a pending payment; Verified and closed.",
                CreatedAtUtc = new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc),
                Actor = "system"
            });
        });

        modelBuilder.Entity<ReconciliationException>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.ResolutionNote).HasMaxLength(1000);
            entity.Property(e => e.CreatedAtUtc).HasConversion(utcConverter);
            entity.Property(e => e.ResolvedAtUtc).HasConversion(utcConverter);
            //two new fields
            entity.Property(e => e.ReopenedAtUtc).HasConversion(utcConverter);
            entity.Property(e => e.ReopenedNote).HasMaxLength(1000);

            entity.Ignore(e => e.DifferenceCents);

            entity.Property(e => e.Version).IsConcurrencyToken();

            entity.HasData(
                new ReconciliationException
                {
                    Id = 1,
                    LoanId = 101,
                    CalculatedBalanceCents = 1191980,
                    ReportedBalanceCents = 1196000,
                    Status = ExceptionStatus.Open,
                    CreatedAtUtc = new DateTime(2026, 12, 15, 9, 0, 0, DateTimeKind.Utc)
                },
                new ReconciliationException
                {
                    Id = 2,
                    LoanId = 102,
                    CalculatedBalanceCents = 1197000,
                    ReportedBalanceCents = 1196000,
                    Status = ExceptionStatus.Open,
                    CreatedAtUtc = new DateTime(2026, 12, 15, 9, 0, 1, DateTimeKind.Utc)

                },
                new ReconciliationException
                {
                    Id = 3,
                    LoanId = 103,
                    CalculatedBalanceCents = 1181980,
                    ReportedBalanceCents = 1191980,
                    Status = ExceptionStatus.Resolved,
                    CreatedAtUtc = new DateTime(2026, 12, 15, 9, 0, 2, DateTimeKind.Utc),
                    ResolvedAtUtc = new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc),
                    ResolutionNote = "Reported balance included a pending payment; Verified and closed."
                }
            );
        });
    }
}