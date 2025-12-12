using Microsoft.EntityFrameworkCore;
using FileStoringService.Models;

namespace FileStoringService.Data;

public class FileStorageContext : DbContext
{
    public FileStorageContext(DbContextOptions<FileStorageContext> contextOptions) : base(contextOptions) { }

    public DbSet<FileEntity> Files { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema("file_storage");

        builder.Entity<FileEntity>(fileEntity =>
        {
            fileEntity.ToTable("files");
            fileEntity.HasKey(e => e.FileId);
            fileEntity.Property(e => e.FileId)
                .HasColumnName("file_id")
                .HasDefaultValueSql("gen_random_uuid()")
                .ValueGeneratedOnAdd();

            fileEntity.Property(e => e.FileName)
                .HasColumnName("file_name")
                .HasMaxLength(255)
                .IsRequired();

            fileEntity.Property(e => e.Content)
                .HasColumnName("content")
                .IsRequired();

            fileEntity.Property(e => e.FileHash)
                .HasColumnName("file_hash")
                .HasMaxLength(64);

            fileEntity.Property(e => e.CreatedAt)
                .HasColumnName("created_at")
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .ValueGeneratedOnAdd();
        });
    }
}