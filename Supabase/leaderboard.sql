create extension if not exists pgcrypto with schema extensions;

create table if not exists public.leaderboard_entries (
    player_id uuid primary key,
    edit_token_hash bytea not null,
    display_name text not null check (char_length(display_name) between 2 and 12),
    score double precision not null default 0 check (score >= 0 and score < 'Infinity'::double precision),
    updated_at timestamptz not null default now()
);

alter table public.leaderboard_entries enable row level security;
revoke all on table public.leaderboard_entries from anon, authenticated;

create or replace function public.get_leaderboard()
returns table (
    rank bigint,
    player_name text,
    score double precision,
    updated_at timestamptz
)
language sql
security definer
set search_path = public, extensions, pg_temp
as $$
    select
        row_number() over (order by entry.score desc, entry.updated_at asc) as rank,
        entry.display_name as player_name,
        entry.score,
        entry.updated_at
    from public.leaderboard_entries as entry
    order by entry.score desc, entry.updated_at asc
    limit 10;
$$;

create or replace function public.submit_score(
    p_player_id uuid,
    p_edit_token text,
    p_player_name text,
    p_score double precision
)
returns table (
    rank bigint,
    player_name text,
    score double precision,
    updated_at timestamptz
)
language plpgsql
security definer
set search_path = public, extensions, pg_temp
as $$
declare
    stored_hash bytea;
    clean_name text;
begin
    clean_name := upper(regexp_replace(trim(p_player_name), '[^A-Za-z0-9 _-]', '', 'g'));

    if p_player_id is null
       or clean_name is null
       or p_edit_token is null
       or char_length(p_edit_token) <> 32
       or char_length(clean_name) not between 2 and 12
       or p_score is null
       or p_score < 0
       or not (p_score < 'Infinity'::double precision) then
        raise exception 'Invalid leaderboard submission';
    end if;

    select entry.edit_token_hash
    into stored_hash
    from public.leaderboard_entries as entry
    where entry.player_id = p_player_id
    for update;

    if found then
        if stored_hash <> extensions.digest(p_edit_token, 'sha256') then
            raise exception 'Invalid leaderboard credentials';
        end if;

        update public.leaderboard_entries as entry
        set display_name = clean_name,
            score = greatest(entry.score, p_score),
            updated_at = now()
        where entry.player_id = p_player_id;
    else
        if (select count(*) from public.leaderboard_entries) >= 10000 then
            raise exception 'Leaderboard capacity reached';
        end if;

        insert into public.leaderboard_entries (
            player_id,
            edit_token_hash,
            display_name,
            score
        ) values (
            p_player_id,
            extensions.digest(p_edit_token, 'sha256'),
            clean_name,
            p_score
        );
    end if;

    return query
    select
        row_number() over (order by entry.score desc, entry.updated_at asc) as rank,
        entry.display_name as player_name,
        entry.score,
        entry.updated_at
    from public.leaderboard_entries as entry
    order by entry.score desc, entry.updated_at asc
    limit 10;
end;
$$;

revoke all on function public.get_leaderboard() from public;
revoke all on function public.submit_score(uuid, text, text, double precision) from public;
grant execute on function public.get_leaderboard() to anon, authenticated;
grant execute on function public.submit_score(uuid, text, text, double precision) to anon, authenticated;

notify pgrst, 'reload schema';
