-- Ranking per game, ordered by Elo.
CREATE VIEW v_game_leaderboard AS
WITH totals AS (
    SELECT
        game_id,
        user_id,
        COUNT(*)                                          AS matches,
        COUNT(*) FILTER (WHERE is_win)                    AS wins,
        COUNT(*) FILTER (WHERE is_draw)                   AS draws,
        COUNT(*) FILTER (WHERE NOT is_win AND NOT is_draw) AS losses
    FROM v_match_results
    GROUP BY game_id, user_id
)
SELECT
    g.group_id,
    r.game_id,
    r.user_id,
    r.rating,
    t.matches,
    t.wins,
    t.draws,
    t.losses,
    -- RANK instead of ROW_NUMBER: two players with the same rating should share a place, and the next
    -- player then gets the place after both (1, 1, 3), just like in sports.
    RANK() OVER (PARTITION BY r.game_id ORDER BY r.rating DESC) AS rank
FROM player_ratings r
JOIN games g  ON g.id = r.game_id
JOIN totals t ON t.game_id = r.game_id AND t.user_id = r.user_id;
