-- Leaderboard with streaks, for one game or for the whole group.
--
-- Parameters: @group_id, @game_id (NULL = overall)
--
-- Values are always sent as parameters and never pasted into the text. That rules out SQL injection.
WITH board AS (
    SELECT user_id, rank, rating, matches, wins, draws, losses
    FROM v_game_leaderboard
    WHERE group_id = @group_id AND game_id = @game_id

    UNION ALL

    SELECT user_id, rank, rating, matches, wins, draws, losses
    FROM v_overall_leaderboard
    WHERE group_id = @group_id AND @game_id::uuid IS NULL
)
SELECT
    b.rank::int                       AS rank,
    b.user_id,
    u.display_name,
    ROUND(b.rating)::int              AS rating,
    b.matches::int                    AS matches,
    b.wins::int                       AS wins,
    b.draws::int                      AS draws,
    b.losses::int                     AS losses,
    COALESCE(s.current_streak, 0)::int AS current_streak,
    COALESCE(s.longest_streak, 0)::int AS longest_streak
FROM board b
JOIN users u ON u.id = b.user_id
-- LEFT JOIN, because a player who has never won has no streak row. IS NOT DISTINCT FROM is an "equals"
-- that also matches NULL with NULL, which is how the overall streaks are stored.
LEFT JOIN v_win_streaks s
    ON  s.group_id = @group_id
    AND s.user_id = b.user_id
    AND s.game_id IS NOT DISTINCT FROM @game_id
ORDER BY b.rank, u.display_name;
