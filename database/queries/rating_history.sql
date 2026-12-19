-- One player's Elo after every match, for the chart.
--
-- Parameters: @group_id, @user_id
SELECT
    r.game_id,
    g.name                     AS game_name,
    r.match_id,
    r.played_at,
    ROUND(r.rating_after)::int AS rating,
    -- LAG fetches the rating from the player's previous match in the same game. The first match has no
    -- previous row, so it is compared with the rating the player started with.
    (ROUND(r.rating_after) - ROUND(LAG(r.rating_after, 1, r.rating_before) OVER (
        PARTITION BY r.game_id
        ORDER BY r.played_at, r.match_id
    )))::int                   AS change
FROM v_match_results r
JOIN games g ON g.id = r.game_id
WHERE r.group_id = @group_id
  AND r.user_id = @user_id
ORDER BY r.played_at, r.match_id;
