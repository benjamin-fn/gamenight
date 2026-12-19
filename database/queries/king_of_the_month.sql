-- Wins per player in one month, best first. Rank 1 is the king.
--
-- Parameters: @group_id, @month (any date in the month), @time_zone (for example Europe/Stockholm)
WITH month AS (
    -- Timestamps are stored in UTC, but a month should start at local midnight. Otherwise a match late on
    -- the 31st could be counted in the wrong month. Comparing played_at with two fixed limits, instead of
    -- converting every row, also lets PostgreSQL use the index on (group_id, played_at).
    SELECT
        DATE_TRUNC('month', @month::timestamp) AT TIME ZONE @time_zone                        AS starts_at,
        (DATE_TRUNC('month', @month::timestamp) + INTERVAL '1 month') AT TIME ZONE @time_zone AS ends_at
),
totals AS (
    SELECT
        r.user_id,
        COUNT(*) FILTER (WHERE r.is_win) AS wins,
        COUNT(*)                         AS matches
    FROM v_match_results r
    CROSS JOIN month
    WHERE r.group_id = @group_id
      AND r.played_at >= month.starts_at
      AND r.played_at < month.ends_at
    GROUP BY r.user_id
)
SELECT
    -- With equal wins, the player who needed fewer matches is ahead. If that is equal too, they share it.
    RANK() OVER (ORDER BY t.wins DESC, t.matches)::int AS rank,
    t.user_id,
    u.display_name,
    t.wins::int    AS wins,
    t.matches::int AS matches
FROM totals t
JOIN users u ON u.id = t.user_id
WHERE t.wins > 0
ORDER BY rank, u.display_name;
