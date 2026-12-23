-- 유저 데이터. 본인 것만 읽을 수 있고, 쓰기는 아래 RPC로만 한다.

create table public.player_profile (
  user_id uuid primary key references auth.users (id) on delete cascade,
  account_id text not null unique check (account_id ~ '^[a-z0-9]{4,16}$'),
  storage bigint not null default 0 check (storage >= 0),
  skills text[] not null default '{}',
  programs text[] not null default '{}',
  best_reward bigint not null default 0,
  ended_at timestamptz,
  created_at timestamptz not null default now()
);

create table public.run_history (
  user_id uuid not null references public.player_profile (user_id) on delete cascade,
  run_id uuid not null,
  folder_id text not null,
  seconds double precision not null,
  destroyed_files int not null,
  reward bigint not null,
  created_at timestamptz not null default now(),
  primary key (user_id, run_id)
);

comment on column public.player_profile.ended_at is '엔딩을 처음 본 시각. 아직이면 null';

alter table public.player_profile enable row level security;
alter table public.run_history enable row level security;
revoke all on public.player_profile, public.run_history from anon, authenticated;
grant select on public.player_profile, public.run_history to authenticated;
create policy "본인 것만 읽기" on public.player_profile for select to authenticated using (user_id = (select auth.uid()));
create policy "본인 것만 읽기" on public.run_history for select to authenticated using (user_id = (select auth.uid()));

insert into public.game_config (key, value, description) values
  ('maxRewardPerFile', 12, '서버 검증용. 등장한 파일 하나당 받을 수 있는 최대 보상. 모든 스킬을 찍은 봇의 최대치가 5.7이다');

-- 가입하면 프로필을 만든다. 아이디@users.ddalkkak.invalid 형식이 아닌 가입은 거부한다
create function private.create_player_profile() returns trigger
language plpgsql security definer set search_path = '' as $$
begin
  if new.email is null or new.email !~ '^[a-z0-9]{4,16}@users\.ddalkkak\.invalid$' then
    raise exception 'invalid account id';
  end if;

  insert into public.player_profile (user_id, account_id) values (new.id, split_part(new.email, '@', 1));
  return new;
end $$;

create trigger create_player_profile after insert on auth.users
  for each row execute function private.create_player_profile();

create function private.config(p_key text) returns numeric
language sql stable security definer set search_path = '' as $$
  select value from public.game_config where key = p_key
$$;

-- 구매와 정산이 겹쳐도 차례로 처리되도록 프로필을 잠근다
create function private.lock_profile() returns public.player_profile
language plpgsql security definer set search_path = '' as $$
declare
  v_profile public.player_profile;
begin
  select * into v_profile from public.player_profile where user_id = auth.uid() for update;
  if not found then raise exception 'profile not found'; end if;
  return v_profile;
end $$;

create function public.finish_run(p_run_id uuid, p_folder_id text, p_seconds double precision, p_destroyed_files int, p_reward bigint)
returns public.player_profile
language plpgsql security definer set search_path = '' as $$
declare
  v_profile public.player_profile := private.lock_profile();
  v_folder public.folders;
  v_max_seconds numeric;
  v_max_reward numeric;
begin
  if exists (select 1 from public.run_history where user_id = v_profile.user_id and run_id = p_run_id) then
    return v_profile;
  end if;

  select * into v_folder from public.folders where id = p_folder_id;
  if not found or (v_folder.required_program is not null and not v_folder.required_program = any (v_profile.programs)) then
    raise exception 'folder is locked';
  end if;

  select private.config('runSeconds') + private.config('maxExtraSeconds') + coalesce(sum(value), 0) + 1 into v_max_seconds
  from public.skill_nodes
  where stat = 'RunSeconds' and op = 'Add' and id = any (v_profile.skills);

  if p_run_id is null or p_seconds is null or p_destroyed_files is null or p_reward is null
    or not p_seconds between private.config('runSeconds') and v_max_seconds
    or p_destroyed_files < 0 or p_reward < 0 then
    raise exception 'invalid run result';
  end if;

  v_max_reward := (private.config('maxFiles') + p_seconds::numeric / v_folder.spawn_interval)
    * private.config('baseFileReward') * v_folder.reward_multiplier * private.config('maxRewardPerFile');
  if p_reward > v_max_reward then raise exception 'reward is too large'; end if;

  insert into public.run_history (user_id, run_id, folder_id, seconds, destroyed_files, reward)
  values (v_profile.user_id, p_run_id, p_folder_id, p_seconds, p_destroyed_files, p_reward);

  update public.player_profile
  set storage = storage + p_reward, best_reward = greatest(best_reward, p_reward)
  where user_id = v_profile.user_id
  returning * into v_profile;
  return v_profile;
end $$;

-- 규칙은 클라이언트의 PlayerProgress와 같다
create function public.buy_skill(p_skill_id text) returns public.player_profile
language plpgsql security definer set search_path = '' as $$
declare
  v_profile public.player_profile := private.lock_profile();
  v_node public.skill_nodes;
  v_owned int;
  v_cost bigint;
begin
  select * into v_node from public.skill_nodes where id = p_skill_id;
  if not found or v_node.id = any (v_profile.skills) then raise exception 'skill is not available'; end if;

  if not ('start' = any (v_node.links) or v_node.links && v_profile.skills or exists (
    select 1 from public.skill_nodes where id = any (v_profile.skills) and v_node.id = any (links)
  )) then
    raise exception 'skill is not linked';
  end if;

  select count(*) into v_owned from public.skill_nodes where branch = v_node.branch and id = any (v_profile.skills);
  v_cost := ceil(private.config('skillBaseCost')::double precision
    * power(private.config('skillCostGrowth')::double precision, v_owned) * v_node.cost_multiplier::double precision);
  if v_profile.storage < v_cost then raise exception 'not enough storage'; end if;

  update public.player_profile
  set storage = storage - v_cost, skills = array_append(skills, v_node.id)
  where user_id = v_profile.user_id
  returning * into v_profile;
  return v_profile;
end $$;

create function public.install_program(p_program_id text) returns public.player_profile
language plpgsql security definer set search_path = '' as $$
declare
  v_profile public.player_profile := private.lock_profile();
  v_next public.programs;
begin
  select * into v_next from public.programs where not id = any (v_profile.programs) order by sort_order limit 1;
  if not found or v_next.id is distinct from p_program_id then raise exception 'program is not available'; end if;
  if v_profile.storage < v_next.cost then raise exception 'not enough storage'; end if;

  update public.player_profile
  set storage = storage - v_next.cost,
    programs = array_append(programs, v_next.id),
    ended_at = case
      when exists (select 1 from public.programs where sort_order > v_next.sort_order) then ended_at
      else coalesce(ended_at, now())
    end
  where user_id = v_profile.user_id
  returning * into v_profile;
  return v_profile;
end $$;

revoke execute on all functions in schema private from public, anon, authenticated;
revoke execute on function public.finish_run, public.buy_skill, public.install_program from public, anon;
grant execute on function public.finish_run, public.buy_skill, public.install_program to authenticated;
