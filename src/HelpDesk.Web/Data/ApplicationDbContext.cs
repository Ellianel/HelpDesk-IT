using HelpDesk.Web.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace HelpDesk.Web.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<Comment> Comments => Set<Comment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(u => u.DisplayName)
                .IsRequired()
                .HasMaxLength(80);

            entity.Property(u => u.IsActive)
                .IsRequired()
                .HasDefaultValue(true);
        });

        builder.Entity<Category>(entity =>
        {
            entity.Property(c => c.Name)
                .IsRequired()
                .HasMaxLength(60);

            entity.Property(c => c.NormalizedName)
                .IsRequired()
                .HasMaxLength(60);

            entity.Property(c => c.IsActive)
                .IsRequired()
                .HasDefaultValue(true);

            entity.HasIndex(c => c.NormalizedName)
                .IsUnique();
        });

        builder.Entity<Ticket>(entity =>
        {
            entity.Property(t => t.Title)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(t => t.Description)
                .IsRequired()
                .HasMaxLength(5000);

            entity.Property(t => t.Resolution)
                .HasMaxLength(5000);

            entity.Property(t => t.Priority)
                .IsRequired()
                .HasDefaultValue(TicketPriority.Medium);

            entity.Property(t => t.Status)
                .IsRequired()
                .HasDefaultValue(TicketStatus.New);

            if (Database.IsSqlServer())
            {
                entity.Property(t => t.RowVersion)
                    .IsRowVersion();
            }
            else
            {
                entity.Property(t => t.RowVersion)
                    .IsConcurrencyToken()
                    .ValueGeneratedNever();
            }

            entity.HasOne(t => t.Category)
                .WithMany(c => c.Tickets)
                .HasForeignKey(t => t.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.CreatedBy)
                .WithMany(u => u.CreatedTickets)
                .HasForeignKey(t => t.CreatedById)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.AssignedTo)
                .WithMany(u => u.AssignedTickets)
                .HasForeignKey(t => t.AssignedToId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(t => t.Status);
            entity.HasIndex(t => t.CreatedById);
            entity.HasIndex(t => t.AssignedToId);
            entity.HasIndex(t => t.CreatedAt);
        });

        builder.Entity<Comment>(entity =>
        {
            entity.Property(c => c.Body)
                .IsRequired()
                .HasMaxLength(2000);

            entity.HasOne(c => c.Ticket)
                .WithMany(t => t.Comments)
                .HasForeignKey(c => c.TicketId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(c => c.Author)
                .WithMany(u => u.Comments)
                .HasForeignKey(c => c.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(c => new { c.TicketId, c.CreatedAt });
        });

        // Silniki nie-SQL Server (np. SQLite w szybkich testach automatycznych) wymagają konwertera dla ORDER BY DateTimeOffset
        if (!Database.IsSqlServer())
        {
            var dtoConverter = new DateTimeOffsetToBinaryConverter();
            builder.Entity<Ticket>().Property(t => t.CreatedAt).HasConversion(dtoConverter);
            builder.Entity<Ticket>().Property(t => t.UpdatedAt).HasConversion(dtoConverter);
            builder.Entity<Ticket>().Property(t => t.ResolvedAt).HasConversion(dtoConverter);
            builder.Entity<Comment>().Property(c => c.CreatedAt).HasConversion(dtoConverter);
        }
    }
}
