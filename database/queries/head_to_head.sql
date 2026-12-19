-- How two players have done against each other, per game.
--
-- Parameters: @group_id, @player_a, @player_b
--
-- Only matches where both took part count. The better placement wins, so a poker night with six players
-- also says something about these two.
SELECT
    g.id                                                   AS game_id,
    g.name                                                 AS game_name,
    COUNT(*)::int                                          AS matches,
    COUNT(*) FILTER (WHERE a.placement < b.placement)::int AS wins_a,
    COUNT(*) FILTER (WHERE a.placement > b.placement)::int AS wins_b,
    COUNT(*) FILTER (WHERE a.placement = b.placement)::int AS draws
FROM v_match_results a
JOIN v_match_results b ON b.match_id = a.match_id AND b.user_id = @player_b
JOIN games g           ON g.id = a.game_id
WHERE a.group_id = @group_id
  AND a.user_id = @player_a
GROUP BY g.id, g.name
ORDER BY matches DESC, g.name;
