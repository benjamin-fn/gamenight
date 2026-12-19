-- Ranking across all games in a group.
--
-- The score is the average Elo weighted by matches played. Counting wins would mostly reward whoever
-- plays most, and a plain average would let one lucky match in a rarely played game count as much as
-- fifty FIFA matches.
CREATE VIEW v_overall_leaderboard AS
WITH totals AS (
    SELECT
        group_id,
        user_id,
        SUM(rating * matches) / SUM(matches) AS rating,
        SUM(matches)                         AS matches,
        SUM(wins)                            AS wins,
        SUM(draws)                           AS draws,
        SUM(losses)                          AS losses
    FROM v_game_leaderboard
    GROUP BY group_id, user_id
)
SELECT
    totals.*,
    RANK() OVER (PARTITION BY group_id ORDER BY rating DESC) AS rank
FROM totals;
