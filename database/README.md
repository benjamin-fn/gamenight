# Database

The tables are created by EF Core migrations. Everything that reads statistics is written by hand here.

| Folder | What it is | How it runs |
| --- | --- | --- |
| `views/` | Reusable views: results, leaderboards, streaks | Created by the `AddReportingViews` migration |
| `queries/` | Parameterized queries on top of the views | Loaded and executed by `StatsService` on request |

The queries are not part of a migration because they need input, such as a group id, every time they run.
Both folders are embedded in the API assembly at build time.

**Changing a view:** never edit a file that has already been released, since a migration only runs once per
database. Add a new file with `CREATE OR REPLACE VIEW` and a new migration that runs it.
