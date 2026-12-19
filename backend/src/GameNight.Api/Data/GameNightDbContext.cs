using GameNight.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace GameNight.Api.Data;

public partial class GameNightDbContext(DbContextOptions<GameNightDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Group> Groups => Set<Group>();
    public DbSet<GroupMember> GroupMembers => Set<GroupMember>();
    public DbSet<Game> Games => Set<Game>();
    public DbSet<Match> Matches => Set<Match>();
    public DbSet<MatchParticipant> MatchParticipants => Set<MatchParticipant>();
    public DbSet<PlayerRating> PlayerRatings => Set<PlayerRating>();
    public DbSet<Tournament> Tournaments => Set<Tournament>();
    public DbSet<TournamentMatch> TournamentMatches => Set<TournamentMatch>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(user =>
        {
            user.Property(u => u.Email).HasMaxLength(200);
            user.Property(u => u.DisplayName).HasMaxLength(40);
            user.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<Group>(group =>
        {
            group.Property(g => g.Name).HasMaxLength(60);
            group.Property(g => g.InviteCode).HasMaxLength(12);
            group.HasIndex(g => g.InviteCode).IsUnique();
            group.HasOne<User>().WithMany().HasForeignKey(g => g.CreatedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<GroupMember>().HasKey(m => new { m.GroupId, m.UserId });

        modelBuilder.Entity<Game>(game =>
        {
            game.Property(g => g.Name).HasMaxLength(60);
            // Enums are stored as text so the hand-written SQL and ad hoc queries stay readable.
            game.Property(g => g.Type).HasConversion<string>().HasMaxLength(20);
            game.HasIndex(g => new { g.GroupId, g.Name }).IsUnique();
        });

        modelBuilder.Entity<Match>(match =>
        {
            match.HasOne<Group>().WithMany().HasForeignKey(m => m.GroupId);
            match.HasOne<User>().WithMany().HasForeignKey(m => m.LoggedById).OnDelete(DeleteBehavior.Restrict);
            // Feeds and "king of the month" always filter on group and time.
            match.HasIndex(m => new { m.GroupId, m.PlayedAt });
        });

        modelBuilder.Entity<MatchParticipant>(participant =>
        {
            participant.HasKey(p => new { p.MatchId, p.UserId });
            participant.HasOne(p => p.User).WithMany().HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Restrict);
            participant.ToTable(t => t.HasCheckConstraint("ck_match_participants_placement", "placement >= 1"));
        });

        modelBuilder.Entity<PlayerRating>(rating =>
        {
            rating.HasKey(r => new { r.GameId, r.UserId });
            rating.HasOne<Game>().WithMany().HasForeignKey(r => r.GameId);
            rating.HasOne<User>().WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Tournament>(tournament =>
        {
            tournament.Property(t => t.Name).HasMaxLength(60);
            tournament.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);
            tournament.HasOne<Group>().WithMany().HasForeignKey(t => t.GroupId);
            tournament.HasOne<User>().WithMany().HasForeignKey(t => t.WinnerId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TournamentMatch>(match =>
        {
            match.HasIndex(m => new { m.TournamentId, m.Round, m.Slot }).IsUnique();
            match.HasOne<User>().WithMany().HasForeignKey(m => m.PlayerAId).OnDelete(DeleteBehavior.Restrict);
            match.HasOne<User>().WithMany().HasForeignKey(m => m.PlayerBId).OnDelete(DeleteBehavior.Restrict);
            match.HasOne<User>().WithMany().HasForeignKey(m => m.WinnerId).OnDelete(DeleteBehavior.Restrict);
            match.HasOne<Match>().WithMany().HasForeignKey(m => m.MatchId).OnDelete(DeleteBehavior.SetNull);
        });

        UseSnakeCaseNames(modelBuilder);
    }

    /// <summary>
    /// PostgreSQL folds unquoted names to lower case. With EF's default "PlayedAt" every hand-written
    /// query would need quotes around every column, so tables and columns become snake_case instead.
    /// </summary>
    private static void UseSnakeCaseNames(ModelBuilder modelBuilder)
    {
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            entity.SetTableName(ToSnakeCase(entity.GetTableName()!));
            foreach (var property in entity.GetProperties())
                property.SetColumnName(ToSnakeCase(property.Name));
            foreach (var key in entity.GetKeys())
                key.SetName(ToSnakeCase(key.GetName()!));
            foreach (var foreignKey in entity.GetForeignKeys())
                foreignKey.SetConstraintName(ToSnakeCase(foreignKey.GetConstraintName()!));
            foreach (var index in entity.GetIndexes())
                index.SetDatabaseName(ToSnakeCase(index.GetDatabaseName()!));
        }
    }

    private static string ToSnakeCase(string name) =>
        WordBoundary().Replace(name, "_").ToLowerInvariant();

    [System.Text.RegularExpressions.GeneratedRegex("(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])")]
    private static partial System.Text.RegularExpressions.Regex WordBoundary();
}
