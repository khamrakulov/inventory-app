using IntentoryApp.Models;
using InventoryApp.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace InventoryApp.Data
{
    public class AppDbContext : IdentityDbContext<ApplicationUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Inventory> Inventories { get; set; }
        public DbSet<Item> Items { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Tag> Tags { get; set; }
        public DbSet<InventoryTag> InventoryTags { get; set; }
        public DbSet<InventoryAccess> InventoryAccesses { get; set; }
        public DbSet<InventoryField> InventoryFields { get; set; }
        public DbSet<Comment> Comments { get; set; }
        public DbSet<Like> Likes { get; set; }

        override protected void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Inventory configuration
            builder.Entity<Inventory>(entity =>
            {
                entity.HasIndex(e => e.Title);
                entity.HasIndex(e => e.CategoryId);
                entity.HasIndex(e => e.CreatedAt);
                entity.HasIndex(e => e.IsPublic);

                entity.HasOne(e => e.Owner)
                    .WithMany()
                    .HasForeignKey(e => e.OwnerId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Category)
                    .WithMany(c => c.Inventories)
                    .HasForeignKey(e => e.CategoryId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Настройка оптимистичной блокировки
                entity.Property(e => e.Version)
                    .IsConcurrencyToken();
            });

            // Item configuration
            builder.Entity<Item>(entity =>
            {
                // Composite unique index для CustomId в рамках одного Inventory
                entity.HasIndex(e => new { e.InventoryId, e.CustomId })
                    .IsUnique();

                entity.HasIndex(e => e.CreatedAt);

                entity.HasOne(e => e.Inventory)
                    .WithMany(i => i.Items)
                    .HasForeignKey(e => e.InventoryId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.CreatedBy)
                    .WithMany()
                    .HasForeignKey(e => e.CreatedById)
                    .OnDelete(DeleteBehavior.Restrict);

                // Настройка оптимистичной блокировки
                entity.Property(e => e.Version)
                    .IsConcurrencyToken();
            });

            // Category configuration
            builder.Entity<Category>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).ValueGeneratedNever();
                entity.HasIndex(e => e.Name).IsUnique();
            });

            // Tag configuration
            builder.Entity<Tag>(entity => { entity.HasIndex(e => e.Name).IsUnique(); });

            // InventoryTag (Many-to-Many) configuration
            builder.Entity<InventoryTag>(entity =>
            {
                entity.HasKey(e => new { e.InventoryId, e.TagId });

                entity.HasOne(e => e.Inventory)
                    .WithMany(i => i.InventoryTags)
                    .HasForeignKey(e => e.InventoryId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Tag)
                    .WithMany(t => t.InventoryTags)
                    .HasForeignKey(e => e.TagId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // InventoryAccess configuration
            builder.Entity<InventoryAccess>(entity =>
            {
                entity.HasIndex(e => new { e.InventoryId, e.UserId })
                    .IsUnique();

                entity.HasOne(e => e.Inventory)
                    .WithMany(i => i.InventoryAccesses)
                    .HasForeignKey(e => e.InventoryId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // InventoryField configuration
            builder.Entity<InventoryField>(entity =>
            {
                entity.HasIndex(e => new { e.InventoryId, e.Name })
                    .IsUnique();

                entity.HasIndex(e => new { e.InventoryId, e.DisplayOrder });

                entity.HasOne(e => e.Inventory)
                    .WithMany(i => i.CustomFields)
                    .HasForeignKey(e => e.InventoryId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Comment configuration
            builder.Entity<Comment>(entity =>
            {
                entity.HasIndex(e => e.CreatedAt);

                entity.HasOne(e => e.Inventory)
                    .WithMany(i => i.Comments)
                    .HasForeignKey(e => e.InventoryId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Author)
                    .WithMany()
                    .HasForeignKey(e => e.AuthorId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Like configuration
            builder.Entity<Like>(entity =>
            {
                entity.HasIndex(e => new { e.ItemId, e.UserId })
                    .IsUnique();

                entity.HasOne(e => e.Item)
                    .WithMany(i => i.Likes)
                    .HasForeignKey(e => e.ItemId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Seed data
            SeedData(builder);
        }

        private static void SeedData(ModelBuilder builder)
        {
            // Seed categories
            builder.Entity<Category>().HasData(
                new Category { Id = "equipment", Name = "Equipment", Description = "Office and technical equipment" },
                new Category { Id = "furniture", Name = "Furniture", Description = "Office furniture and fixtures" },
                new Category { Id = "books", Name = "Books", Description = "Books and publications" },
                new Category { Id = "documents", Name = "Documents", Description = "Important documents and files" },
                new Category { Id = "other", Name = "Other", Description = "Other items" }
            );
        }

        public override int SaveChanges()
        {
            UpdateTimestamps();
            return base.SaveChanges();
        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            UpdateTimestamps();
            return base.SaveChangesAsync(cancellationToken);
        }
        
        private void UpdateTimestamps()
        {
            var entries = ChangeTracker.Entries()
                .Where(e => e.Entity is Inventory || e.Entity is Item || e.Entity is Comment);

            foreach (var entry in entries)
            {
                if (entry.State == EntityState.Modified)
                {
                    if (entry.Entity is Inventory inventory)
                    {
                        inventory.UpdatedAt = DateTime.UtcNow;
                    }
                    else if (entry.Entity is Item item)
                    {
                        item.UpdatedAt = DateTime.UtcNow;
                    }
                    else if (entry.Entity is Comment comment)
                    {
                        comment.UpdatedAt = DateTime.UtcNow;
                    }
                }
            }
        }
    }
}
