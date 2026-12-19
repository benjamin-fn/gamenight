using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GameNight.Api.Data.Migrations
{
    /// <summary>
    /// Creates the hand-written views from /database/views. Running them as a migration means the views
    /// and the tables they read always have matching versions.
    /// </summary>
    public partial class AddReportingViews : Migration
    {
        // In dependency order: the later views read from the earlier ones.
        private static readonly string[] Views =
        [
            "views/001_match_results.sql",
            "views/002_game_leaderboard.sql",
            "views/003_overall_leaderboard.sql",
            "views/004_win_streaks.sql",
        ];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var view in Views)
                migrationBuilder.Sql(SqlFiles.Read(view));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) =>
            migrationBuilder.Sql(
                "DROP VIEW v_win_streaks; DROP VIEW v_overall_leaderboard; DROP VIEW v_game_leaderboard; DROP VIEW v_match_results;");
    }
}
