-- Summaries of the play data, for the dashboard and for questions. They show real phones only; "set raccoon.test = 'on'" shows our test runs instead.
create or replace view raccoon.e as select * from raccoon.events where test = (coalesce(current_setting('raccoon.test', true), '') = 'on');

create or replace view raccoon.matches as
select at, player, session, build, data->>'mode' as mode, (data->>'finished')::boolean as finished, data->>'twist' as twist, data->>'raccoon' as raccoon, (data->>'score')::int as score, (data->>'place')::int as place,
  (data->>'people')::int as people, (data->>'time')::float as seconds, (data->>'first_bank')::float as first_bank, (data->>'caught')::int as caught, (data->>'fps')::float as fps, (data->>'fps_want')::int as fps_want, (data->>'hitches')::int as hitches, (data->>'delay')::float * 1000 / 30 as delay_ms, data
from raccoon.e where name = 'match';

create or replace view raccoon.sessions as
select session, player, min(at) as began, extract(epoch from max(at) - min(at)) / 60 as minutes, count(*) filter (where name = 'match') as matches from raccoon.e group by 1, 2;

create or replace view raccoon.headline as
with w as (select case when began > now() - interval '7 days' then 'now' else 'before' end as week, * from raccoon.sessions where began > now() - interval '14 days')
select count(distinct player) filter (where week = 'now') as players, count(distinct player) filter (where week = 'before') as players_before,
  coalesce(sum(matches) filter (where week = 'now'), 0) as matches, coalesce(sum(matches) filter (where week = 'before'), 0) as matches_before,
  round((percentile_cont(0.5) within group (order by minutes) filter (where week = 'now'))::numeric, 1) as minutes, round((percentile_cont(0.5) within group (order by minutes) filter (where week = 'before'))::numeric, 1) as minutes_before,
  round(coalesce(sum(matches) filter (where week = 'now'), 0)::numeric / nullif(count(distinct player) filter (where week = 'now'), 0), 1) as per_player,
  (select to_char(max(got) at time zone 'utc', 'YYYY-MM-DD HH24:MI') from raccoon.e) as latest,
  round(pg_total_relation_size('raccoon.events'::regclass) / 1048576.0, 1) as stored_mb
from w;

create or replace view raccoon.daily as
select to_char(d, 'YYYY-MM-DD') as day, count(distinct e.player) as players, count(distinct e.player) filter (where f.first = d::date) as new_players, count(*) filter (where e.name = 'match') as matches
from generate_series(current_date - 29, current_date, interval '1 day') d left join raccoon.e e on e.at >= d and e.at < d + interval '1 day' left join (select player, min(at)::date as first from raccoon.e group by 1) f on f.player = e.player
group by d order by d;

create or replace view raccoon.retention as
with p as (select player, min(at)::date as first, max(at)::date as last from raccoon.e group by 1)
select n as day, count(p.player) as players, count(p.player) filter (where p.last >= p.first + n) as returned, round(100.0 * count(p.player) filter (where p.last >= p.first + n) / nullif(count(p.player), 0)) as percent
from unnest(array[1, 3, 7, 14, 30]) n left join p on p.first <= current_date - n group by n order by n;

create or replace view raccoon.funnel as
with p as (select player, count(*) filter (where name = 'match_start') as started, count(*) filter (where name = 'match' and (data->>'finished')::boolean) as finished,
    count(*) filter (where name = 'shop' and data->>'did' = 'buy') as bought, count(*) filter (where name = 'match' and (data->>'people')::int > 1) as friends from raccoon.e group by 1)
select s.n, s.step, s.players, round(100.0 * s.players / nullif(first_value(s.players) over (order by s.n), 0)) as percent from (
  select 1 as n, 'Said yes to sharing' as step, count(*) as players from p union all select 2, 'Started a match', count(*) from p where started > 0 union all select 3, 'Finished a match', count(*) from p where finished > 0
  union all select 4, 'Finished 3 matches', count(*) from p where finished >= 3 union all select 5, 'Finished 10 matches', count(*) from p where finished >= 10
  union all select 6, 'Bought an outfit', count(*) from p where bought > 0 union all select 7, 'Played with friends', count(*) from p where friends > 0) s order by s.n;

create or replace view raccoon.modes as
select m.what, m.kind, count(*) as matches, round(100.0 * count(*) filter (where place = 1) / count(*)) as won, round((percentile_cont(0.5) within group (order by score))::numeric) as score, round((percentile_cont(0.5) within group (order by nullif(first_bank, -1)))::numeric) as first_bank, round(avg(caught), 1) as caught
from (select 'mode' as what, mode as kind, * from raccoon.matches where finished union all select 'twist', twist, * from raccoon.matches where finished) m group by 1, 2 order by 1, 3 desc;

create or replace view raccoon.raccoons as
select raccoon, count(*) as matches, count(distinct player) as players, round(100.0 * count(*) filter (where place = 1) / count(*)) as won, round(avg(score)) as score from raccoon.matches where finished group by 1 order by 2 desc;

create or replace view raccoon.gadgets as
select k.key as gadget, sum(v) filter (where f = 'took') as taken, sum(v) filter (where f in ('threw', 'laid')) as used, sum(v) filter (where f = 'hit') as hits, sum(v) filter (where f = 'hit_by') as got_you
from raccoon.matches m cross join unnest(array['took', 'threw', 'laid', 'hit', 'hit_by']) f cross join lateral (select key, value::int as v from jsonb_each_text(m.data->f)) k group by 1 order by 3 desc nulls last;

create or replace view raccoon.rooms as
select k.key as room, round((100 * sum(value::float) / sum(sum(value::float)) over ())::numeric, 1) as percent, round(sum(value::float) / 60) as minutes from raccoon.matches m cross join lateral jsonb_each_text(m.data->'rooms') k group by 1 order by 2 desc;

create or replace view raccoon.shop as
select data->>'item' as item, max((data->>'price')::int) as price, count(*) filter (where data->>'did' = 'buy') as bought, count(*) filter (where data->>'did' = 'too_dear') as too_dear, count(*) filter (where data->>'did' = 'locked') as locked, count(*) filter (where data->>'did' = 'wear') as worn
from raccoon.e where name = 'shop' group by 1 order by 3 desc, 4 desc, 5 desc;

create or replace view raccoon.online as
select case when (data->>'host')::boolean then 'Host' else 'Join' end as what, count(*) filter (where name = 'room_try') as tries, count(*) filter (where name = 'room_in') as worked, round((percentile_cont(0.5) within group (order by (data->>'after')::float) filter (where name = 'room_in'))::numeric, 1) as seconds
from raccoon.e where name in ('room_try', 'room_in') group by 1 order by 1;

create or replace view raccoon.troubles as
select kind, what, count(*) as times, count(distinct player) as players, max(build) as build, to_char(max(at) at time zone 'utc', 'YYYY-MM-DD HH24:MI') as last from (
  select 'Error' as kind, left(data->>'text', 160) as what, player, build, at from raccoon.e where name = 'error' union all select 'Closed unexpectedly', 'on ' || (data->>'screen'), player, build, at from raccoon.e where name = 'crash'
  union all select 'Room ended', data->>'why', player, build, at from raccoon.e where name = 'room_out' union all select 'Low memory', 'on ' || (data->>'screen'), player, build, at from raccoon.e where name = 'low_memory') t group by 1, 2 order by 3 desc limit 40;

create or replace view raccoon.devices as
select s.model, count(distinct m.player) as players, count(*) as matches, round((percentile_cont(0.5) within group (order by m.fps))::numeric) as fps, min(round(m.fps::numeric)) as slowest, round(avg(m.hitches), 1) as hitches, round(avg(m.delay_ms)) as delay_ms
from raccoon.matches m join (select session, max(data->>'model') as model from raccoon.e where name = 'start' group by 1) s using (session) group by 1 order by 3 desc;

create or replace view raccoon.leaving as
select data->>'screen' as screen, count(*) as times, round(100.0 * count(*) / sum(count(*)) over ()) as percent from (select distinct on (session) session, data from raccoon.e where name in ('pause', 'quit') order by session, at desc, seq desc) x group by 1 order by 2 desc;
