using Michi.API.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Michi.API.Data
{
    public class AppDbContext : IdentityDbContext<User, IdentityRole<Guid>, Guid>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options) { }

        public DbSet<Trip> Trips { get; set; }
        public DbSet<Place> Places { get; set; }
        public DbSet<TripStage> TripStages { get; set; }
        public DbSet<Post> Posts { get; set; }
        public DbSet<Comment> Comments { get; set; }
        public DbSet<Like> Likes { get; set; }
        public DbSet<Photo> Photos { get; set; }
        public DbSet<Friendship> Friendships { get; set; }

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            TouchUpdatedAt();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(
            bool acceptAllChangesOnSuccess,
            CancellationToken cancellationToken = default
        )
        {
            TouchUpdatedAt();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            builder.HasPostgresExtension("postgis");

            ConfigureUser(builder);
            ConfigureTrip(builder);
            ConfigurePlace(builder);
            ConfigureTripStage(builder);
            ConfigurePost(builder);
            ConfigureComment(builder);
            ConfigureLike(builder);
            ConfigurePhoto(builder);
            ConfigureFriendship(builder);
        }

        private static void ConfigureUser(ModelBuilder builder)
        {
            builder.Entity<User>(entity =>
            {
                entity.ToTable("Users");
                entity.Property(user => user.DisplayName).IsRequired().HasMaxLength(100);
                entity.Property(user => user.AvatarUrl).HasMaxLength(2048);
                entity.Property(user => user.Status).HasConversion<string>().HasMaxLength(16);
                entity.Property(user => user.CreatedAt).IsRequired();
                entity.Property(user => user.UpdatedAt).IsRequired();
                entity.HasIndex(user => user.NormalizedEmail).IsUnique();
            });
        }

        private static void ConfigureTrip(ModelBuilder builder)
        {
            builder.Entity<Trip>(entity =>
            {
                entity.ToTable("Trips", table =>
                    table.HasCheckConstraint("CK_Trips_ValidDates", "\"EndDate\" >= \"StartDate\"")
                );
                entity.HasKey(trip => trip.Id);
                entity.Property(trip => trip.Title).IsRequired().HasMaxLength(200);
                entity.Property(trip => trip.Description).HasMaxLength(5_000);
                entity.Property(trip => trip.Visibility).HasConversion<string>().HasMaxLength(16);

                entity
                    .HasOne(trip => trip.User)
                    .WithMany(user => user.Trips)
                    .HasForeignKey(trip => trip.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }

        private static void ConfigurePlace(ModelBuilder builder)
        {
            builder.Entity<Place>(entity =>
            {
                entity.ToTable("Places");
                entity.HasKey(place => place.Id);
                entity.HasIndex(place => new { place.TripId, place.Position }).IsUnique();
                entity.Property(place => place.Name).IsRequired().HasMaxLength(200);
                entity
                    .Property(place => place.CountryCode)
                    .IsRequired()
                    .HasMaxLength(2)
                    .IsFixedLength();
                entity
                    .Property(place => place.Location)
                    .IsRequired()
                    .HasColumnType("geometry(Point,4326)");
                entity.HasIndex(place => place.Location).HasMethod("GIST");

                entity
                    .HasOne(place => place.Trip)
                    .WithMany(trip => trip.Places)
                    .HasForeignKey(place => place.TripId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }

        private static void ConfigureTripStage(ModelBuilder builder)
        {
            builder.Entity<TripStage>(entity =>
            {
                entity.ToTable("TripStages");
                entity.HasKey(stage => stage.Id);
                entity.HasIndex(stage => new { stage.TripId, stage.Order }).IsUnique();
                entity.Property(stage => stage.Transport).HasConversion<string>().HasMaxLength(16);
                entity.Property(stage => stage.Geometry).HasColumnType("geometry(LineString,4326)");

                entity
                    .HasOne(stage => stage.Trip)
                    .WithMany(trip => trip.Stages)
                    .HasForeignKey(stage => stage.TripId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity
                    .HasOne(stage => stage.StartPlace)
                    .WithMany()
                    .HasForeignKey(stage => stage.StartPlaceId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity
                    .HasOne(stage => stage.DestinationPlace)
                    .WithMany()
                    .HasForeignKey(stage => stage.DestinationPlaceId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }

        private static void ConfigurePost(ModelBuilder builder)
        {
            builder.Entity<Post>(entity =>
            {
                entity.ToTable("Posts");
                entity.HasKey(post => post.Id);
                entity.Property(post => post.Content).IsRequired().HasMaxLength(10_000);
                entity.Property(post => post.Visibility).HasConversion<string>().HasMaxLength(16);
                entity.HasIndex(post => new { post.UserId, post.CreatedAt });

                entity
                    .HasOne(post => post.User)
                    .WithMany(user => user.Posts)
                    .HasForeignKey(post => post.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity
                    .HasOne(post => post.Trip)
                    .WithMany(trip => trip.Posts)
                    .HasForeignKey(post => post.TripId)
                    .OnDelete(DeleteBehavior.SetNull);
            });
        }

        private static void ConfigureComment(ModelBuilder builder)
        {
            builder.Entity<Comment>(entity =>
            {
                entity.ToTable("Comments");
                entity.HasKey(comment => comment.Id);
                entity.Property(comment => comment.Content).IsRequired().HasMaxLength(5_000);
                entity.HasIndex(comment => new { comment.PostId, comment.CreatedAt });

                entity
                    .HasOne(comment => comment.Post)
                    .WithMany(post => post.Comments)
                    .HasForeignKey(comment => comment.PostId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity
                    .HasOne(comment => comment.User)
                    .WithMany(user => user.Comments)
                    .HasForeignKey(comment => comment.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }

        private static void ConfigureLike(ModelBuilder builder)
        {
            builder.Entity<Like>(entity =>
            {
                entity.ToTable("Likes");
                entity.HasKey(like => new { like.PostId, like.UserId });

                entity
                    .HasOne(like => like.Post)
                    .WithMany(post => post.Likes)
                    .HasForeignKey(like => like.PostId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity
                    .HasOne(like => like.User)
                    .WithMany(user => user.Likes)
                    .HasForeignKey(like => like.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }

        private static void ConfigurePhoto(ModelBuilder builder)
        {
            builder.Entity<Photo>(entity =>
            {
                entity.ToTable("Photos");
                entity.HasKey(photo => photo.Id);
                entity.Property(photo => photo.Url).IsRequired().HasMaxLength(2048);

                entity
                    .HasOne(photo => photo.Trip)
                    .WithMany(trip => trip.Photos)
                    .HasForeignKey(photo => photo.TripId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity
                    .HasOne(photo => photo.TripStage)
                    .WithMany(stage => stage.Photos)
                    .HasForeignKey(photo => photo.TripStageId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity
                    .HasOne(photo => photo.Post)
                    .WithMany(post => post.Photos)
                    .HasForeignKey(photo => photo.PostId)
                    .OnDelete(DeleteBehavior.SetNull);
            });
        }

        private static void ConfigureFriendship(ModelBuilder builder)
        {
            builder.Entity<Friendship>(entity =>
            {
                entity.ToTable("Friendships", table =>
                    table.HasCheckConstraint(
                        "CK_Friendships_NotSelf",
                        "\"InviterId\" <> \"InviteeId\""
                    )
                );
                entity.HasKey(friendship => friendship.Id);
                entity
                    .HasIndex(friendship => new { friendship.InviterId, friendship.InviteeId })
                    .IsUnique();
                entity
                    .Property(friendship => friendship.Status)
                    .HasConversion<string>()
                    .HasMaxLength(16);

                entity
                    .HasOne(friendship => friendship.Inviter)
                    .WithMany()
                    .HasForeignKey(friendship => friendship.InviterId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity
                    .HasOne(friendship => friendship.Invitee)
                    .WithMany()
                    .HasForeignKey(friendship => friendship.InviteeId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }

        private void TouchUpdatedAt()
        {
            var now = DateTime.UtcNow;

            foreach (
                var entry in ChangeTracker.Entries().Where(e => e.State == EntityState.Modified)
            )
            {
                switch (entry.Entity)
                {
                    case User user:
                        user.UpdatedAt = now;
                        break;
                    case Trip trip:
                        trip.UpdatedAt = now;
                        break;
                    case Post post:
                        post.UpdatedAt = now;
                        break;
                }
            }
        }
    }
}
