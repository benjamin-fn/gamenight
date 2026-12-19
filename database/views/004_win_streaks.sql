-- Current and longest win streak per player.
--
-- This is the classic "gaps and islands" problem: find runs of consecutive wins in an ordered list.
-- Rows with a game_id are the streak in that game. Rows where game_id is NULL are the streak across all
-- games in the group.
CREATE VIEW v_win_streaks AS
WITH scoped AS (
    -- Each result is used twice: once for its own game and once for the group as a whole. The rest of
    -- the view can then treat both cases the same.
    SELECT r.group_id, scope.game_id, r.user_id, r.match_id, r.played_at, r.is_win
    FROM v_match_results r
    CROSS JOIN LATERAL (VALUES (r.game_id), (NULL::uuid)) AS scope (game_id)
),
marked AS (
    SELECT
        scoped.*,
        -- LAG looks at the player's previous match. A win that does not follow another win starts a new
        -- streak. The default FALSE covers the very first match, which has no previous row.
        CASE WHEN is_win AND NOT LAG(is_win, 1, FALSE) OVER player_matches THEN 1 ELSE 0 END AS starts_streak,
        -- Counted from the newest match, so the row with 1 tells if a streak is still alive.
        ROW_NUMBER() OVER (
            PARTITION BY group_id, game_id, user_id
            ORDER BY played_at DESC, match_id DESC
        ) AS newest_first
    FROM scoped
    WINDOW player_matches AS (PARTITION BY group_id, game_id, user_id ORDER BY played_at, match_id)
),
numbered AS (
    SELECT
        marked.*,
        -- A running total of the start marks gives every match in the same streak the same number.
        SUM(starts_streak) OVER (
            PARTITION BY group_id, game_id, user_id
            ORDER BY played_at, match_id
        ) AS streak_number
    FROM marked
),
streaks AS (
    SELECT
        group_id,
        game_id,
        user_id,
        COUNT(*)               AS length,
        -- The streak is current only if the player's newest match is part of it.
        MIN(newest_first) = 1  AS is_current
    FROM numbered
    WHERE is_win
    GROUP BY group_id, game_id, user_id, streak_number
)
SELECT
    group_id,
    game_id,
    user_id,
    COALESCE(MAX(length) FILTER (WHERE is_current), 0) AS current_streak,
    MAX(length)                                        AS longest_streak
FROM streaks
GROUP BY group_id, game_id, user_id;
