-- Where the play data goes. The database is shared with something else, so all of this lives in its own schema, which the public API can't reach.
-- The game's key may only call the two functions at the end: add events, and erase its own. It can't read anything.
create schema if not exists raccoon;

create table raccoon.events (
  id bigint generated always as identity primary key,
  got timestamptz not null default now(),          -- when it arrived
  at timestamptz not null,                         -- when it happened, by the server's clock
  player uuid not null,                            -- a random number made on the phone
  session uuid not null,
  seq int not null,                                -- counts up within a session, so nothing is stored twice
  name text not null,
  build text not null,
  test boolean not null,                           -- from our own test runs, not from a phone
  data jsonb not null,
  unique (session, seq)
);
create index on raccoon.events (name, at);
create index on raccoon.events (player, got);
alter table raccoon.events enable row level security;

create table raccoon.hours (hour timestamptz primary key, events int not null);   -- how much came in, for the limit below
alter table raccoon.hours enable row level security;

create function public.raccoon_track(p_player uuid, p_now double precision, p_test boolean, p_events jsonb) returns int
language plpgsql security definer set search_path = '' as $$
declare n int; total int;
begin
  if jsonb_typeof(p_events) <> 'array' then raise exception 'events must be a list' using errcode = '22023'; end if;
  n := jsonb_array_length(p_events);
  if n = 0 then return 0; end if;
  if n > 200 or octet_length(p_events::text) > 300000 then raise exception 'too much at once' using errcode = '22023'; end if;
  -- Limits, because anyone can take the key out of the app: per phone, for everybody together, and for the space it all takes.
  if (select count(*) from raccoon.events where player = p_player and got > now() - interval '1 hour') > 3000 then return -1; end if;
  if pg_catalog.pg_total_relation_size('raccoon.events'::regclass) > 250 * 1024 * 1024 then return -2; end if;
  insert into raccoon.hours as h values (date_trunc('hour', now()), n) on conflict (hour) do update set events = h.events + excluded.events returning h.events into total;
  if total > 60000 then return -3; end if;

  insert into raccoon.events (at, player, session, seq, name, build, test, data)
  select greatest(now() - interval '30 days', least(now(), now() - make_interval(secs => p_now - (e->>'t')::double precision))),
         p_player, (e->>'s')::uuid, (e->>'n')::int, e->>'e', left(coalesce(e->>'v', '?'), 16), p_test, coalesce(e->'d', '{}'::jsonb)
  from jsonb_array_elements(p_events) e
  where e->>'e' ~ '^[a-z_]{2,24}$' and octet_length(coalesce(e->'d', '{}'::jsonb)::text) <= 6000
  on conflict (session, seq) do nothing;
  get diagnostics n = row_count;

  if random() < 0.005 then   -- tidy up now and then
    delete from raccoon.events where got < now() - interval '400 days' or test and got < now() - interval '7 days';
    delete from raccoon.hours where hour < now() - interval '30 days';
  end if;
  return n;
end $$;

-- The random number is only known to the phone it was made on, so knowing it is enough to erase what belongs to it.
create function public.raccoon_forget(p_player uuid) returns int
language plpgsql security definer set search_path = '' as $$
declare n int;
begin delete from raccoon.events where player = p_player; get diagnostics n = row_count; return n; end $$;

revoke all on function public.raccoon_track(uuid, double precision, boolean, jsonb), public.raccoon_forget(uuid) from public, authenticated;
grant execute on function public.raccoon_track(uuid, double precision, boolean, jsonb), public.raccoon_forget(uuid) to anon;
