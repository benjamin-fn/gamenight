-- One row per player and match, with the outcome spelled out.
--
-- Every other view and query builds on this one. That way "what counts as a win" is decided in a single
-- place and the leaderboard can never disagree with the streaks.
CREATE VIEW v_match_results AS
SELECT
    m.id                                   AS match_id,
    m.group_id,
    m.game_id,
    m.played_at,
    p.user_id,
    p.placement,
    p.score,
    p.rating_before,
    p.rating_after,
    -- A shared first place is a draw, not a win. COUNT(*) OVER counts how many players have the same
    -- placement in the same match, without collapsing the rows the way GROUP BY would.
    p.placement = 1 AND COUNT(*) OVER same_place = 1 AS is_win,
    p.placement = 1 AND COUNT(*) OVER same_place > 1 AS is_draw
FROM matches m
JOIN match_participants p ON p.match_id = m.id
WINDOW same_place AS (PARTITION BY m.id, p.placement);
