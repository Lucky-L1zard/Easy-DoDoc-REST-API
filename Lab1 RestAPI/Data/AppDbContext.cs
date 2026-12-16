using Microsoft.EntityFrameworkCore;
using Lab1_RestAPI.Models;

namespace Lab1_RestAPI.Data
{
    public class AppDbContext : DbContext
    {
        public DbSet<Document> Documents => Set<Document>();
        public DbSet<DocumentType> DocumentTypes => Set<DocumentType>();
        public DbSet<DocumentReview> DocumentReviews => Set<DocumentReview>();

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Document>()
                .HasMany(d => d.DocumentTypes)
                .WithMany(t => t.Documents)
                .UsingEntity(j => j.ToTable("DocumentToDocumentTypes"));

            modelBuilder.Entity<DocumentReview>()
                .HasOne(r => r.Document)
                .WithMany(d => d.Reviews)
                .HasForeignKey(r => r.DocumentId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
