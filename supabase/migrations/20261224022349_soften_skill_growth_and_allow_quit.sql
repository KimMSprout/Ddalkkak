-- 피해 곱하기 노드를 낮추고 다운로드 폴더를 단단하게 한다.

update public.skill_nodes set value = 1.5, display_name = '클릭 피해 ×1.5' where id = 'click_boost_1';
update public.skill_nodes set value = 1.75, display_name = '클릭 피해 ×1.75' where id = 'click_boost_2';
update public.skill_nodes set value = 2.5, display_name = '클릭 피해 ×2.5' where id = 'click_boost_3';
update public.skill_nodes set value = 1.5, display_name = '자동 피해 ×1.5' where id = 'auto_boost_1';
update public.skill_nodes set value = 1.75, display_name = '자동 피해 ×1.75' where id = 'auto_boost_2';
update public.skill_nodes set value = 2.5, display_name = '자동 피해 ×2.5' where id = 'auto_boost_3';

update public.folders set hp_multiplier = 8 where id = 'download';

-- 판을 도중에 끝낼 수 있으므로 제한 시간을 채우지 않은 결과도 받는다. 나머지 검증은 그대로다.
create or replace function public.finish_run(p_run_id uuid, p_folder_id text, p_seconds double precision, p_destroyed_files int, p_reward bigint)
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
    or not p_seconds between 0 and v_max_seconds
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
