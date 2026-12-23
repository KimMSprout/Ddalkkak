-- 기획 데이터. 대시보드에서 직접 고치며, 로그인한 유저는 읽기만 할 수 있다.

create table public.programs (
  id text primary key,
  display_name text not null,
  description text not null default '',
  sort_order int not null unique,
  cost bigint not null check (cost >= 0)
);

create table public.file_types (
  id text primary key,
  display_name text not null,
  hp numeric not null check (hp > 0),
  reward numeric not null check (reward >= 0),
  width int not null check (width > 0),
  height int not null check (height > 0),
  required_program text references public.programs (id)
);

create table public.folders (
  id text primary key,
  display_name text not null,
  sort_order int not null unique,
  hp_multiplier numeric not null check (hp_multiplier > 0),
  reward_multiplier numeric not null check (reward_multiplier >= 0),
  spawn_interval numeric not null check (spawn_interval > 0),
  required_program text references public.programs (id),
  spawns jsonb not null check (jsonb_typeof(spawns) = 'array')
);

create table public.augments (
  id text primary key,
  display_name text not null,
  description text not null default '',
  stat text not null,
  op text not null check (op in ('Add', 'Percent', 'Multiply')),
  value numeric not null
);

create table public.skill_nodes (
  id text primary key,
  branch text not null,
  x int not null,
  y int not null,
  links text[] not null check (cardinality(links) > 0),
  display_name text not null,
  stat text not null,
  op text not null check (op in ('Add', 'Percent', 'Multiply')),
  value numeric not null,
  cost_multiplier numeric not null default 1 check (cost_multiplier > 0),
  unique (x, y)
);

create table public.game_config (
  key text primary key,
  value numeric not null,
  description text not null default ''
);

create table public.data_version (
  id boolean primary key default true check (id),
  version bigint not null
);

comment on column public.folders.spawns is '[{"file": 파일 종류 id, "weight": 비중}, ...]';
comment on column public.skill_nodes.links is '이어진 노드 id. 방향은 없고, start는 처음부터 열려 있다는 뜻';
comment on column public.programs.sort_order is '설치 순서. 마지막 프로그램을 설치하면 엔딩';

insert into public.programs (id, display_name, sort_order, cost, description) values
  ('unzipper', '압축 해제기', 1, 150, '압축 파일이 나타납니다. 부수면 작은 파일 4개로 터집니다.'),
  ('download_manager', '다운로드 관리자', 2, 800, '다운로드 폴더가 열립니다. 더 단단하고 보상이 큽니다.'),
  ('antivirus', '백신', 3, 4000, '바이러스를 찾아냅니다. 보상이 크지만 방치하면 옆 파일을 감염시킵니다.'),
  ('admin_rights', '관리자 권한', 4, 20000, '시스템 폴더가 열립니다. 가장 단단하고 보상도 가장 큽니다.'),
  ('os_upgrade', 'OS 업그레이드', 5, 100000, '새 운영체제로 업그레이드합니다.');

insert into public.file_types (id, display_name, hp, reward, width, height, required_program) values
  ('Normal', '일반 파일', 1, 1, 1, 1, null),
  ('Clock', '시계', 1, 0, 1, 1, null),
  ('Popup', '광고 팝업', 8, 10, 3, 2, null),
  ('Video', '동영상', 4, 5, 2, 2, null),
  ('Zip', '압축 파일', 2, 0, 1, 1, 'unzipper'),
  ('Virus', '바이러스', 2, 6, 1, 1, 'antivirus'),
  ('Encrypted', '암호화 파일', 3, 4, 1, 1, null);

insert into public.folders (id, display_name, sort_order, hp_multiplier, reward_multiplier, spawn_interval, required_program, spawns) values
  ('desktop', '바탕화면', 1, 1, 1, 0.6, null,
   '[{"file":"Normal","weight":88},{"file":"Clock","weight":2},{"file":"Popup","weight":10},{"file":"Zip","weight":8},{"file":"Virus","weight":6}]'),
  ('download', '다운로드', 2, 4, 5, 0.4, 'download_manager',
   '[{"file":"Normal","weight":50},{"file":"Clock","weight":2},{"file":"Popup","weight":15},{"file":"Video","weight":20},{"file":"Zip","weight":10},{"file":"Virus","weight":8}]'),
  ('system', '시스템', 3, 16, 25, 0.25, 'admin_rights',
   '[{"file":"Normal","weight":35},{"file":"Clock","weight":2},{"file":"Popup","weight":15},{"file":"Video","weight":15},{"file":"Encrypted","weight":15},{"file":"Zip","weight":10},{"file":"Virus","weight":12}]');

insert into public.augments (id, display_name, description, stat, op, value) values
  ('double_click', '더블클릭', '클릭이 두 번 들어갈 확률 +20%p', 'DoubleClickChance', 'Add', 0.2),
  ('critical_click', '치명적 클릭', '치명타 확률 +10%p', 'CritChance', 'Add', 0.1),
  ('rapid_click', '연타 가속', '연속 클릭마다 클릭 피해 +2%, 최대 +40%', 'ClickRamp', 'Add', 1),
  ('big_pointer', '큰 포인터', '자동 피해 반경 +25%', 'AutoRadius', 'Percent', 0.25),
  ('helper_cursor', '보조 커서', '자동 피해를 주는 보조 커서 +1', 'HelperCursors', 'Add', 1),
  ('overload', '과부하', '자동 피해 간격 ×0.8', 'AutoInterval', 'Multiply', 0.8),
  ('alarm_clock', '알람 시계', '시계 파일 효과 +100%', 'ClockSeconds', 'Percent', 1),
  ('overtime', '연장 근무', '레벨업할 때마다 남은 시간 +3초', 'LevelUpSeconds', 'Add', 3),
  ('chain_delete', '연쇄 삭제', '부순 파일 최대 HP의 10%를 주변 파일에 피해', 'ChainDamageRatio', 'Add', 0.1),
  ('popup_killer', '팝업 킬러', '광고 팝업에 주는 피해와 보상 +50%', 'PopupBonus', 'Add', 0.5);

insert into public.skill_nodes (id, branch, x, y, links, display_name, stat, op, value) values
  ('click_damage_1', 'Click', 0, 1, '{start}', '클릭 피해 +2', 'ClickDamage', 'Add', 2),
  ('crit_chance_1', 'Click', -1, 2, '{click_damage_1}', '치명타 확률 +10%p', 'CritChance', 'Add', 0.1),
  ('click_damage_2', 'Click', 1, 2, '{click_damage_1}', '클릭 피해 +3', 'ClickDamage', 'Add', 3),
  ('crit_power_1', 'Click', -2, 3, '{crit_chance_1}', '치명타 배율 +0.5', 'CritMultiplier', 'Add', 0.5),
  ('click_damage_3', 'Click', 0, 3, '{crit_chance_1,click_damage_2}', '클릭 피해 +3', 'ClickDamage', 'Add', 3),
  ('click_boost_1', 'Click', 2, 3, '{click_damage_2}', '클릭 피해 ×2', 'ClickDamage', 'Multiply', 2),
  ('crit_power_2', 'Click', -2, 4, '{crit_power_1}', '치명타 배율 +0.5', 'CritMultiplier', 'Add', 0.5),
  ('click_boost_2', 'Click', 0, 4, '{click_damage_3}', '클릭 피해 ×2.5', 'ClickDamage', 'Multiply', 2.5),
  ('double_click', 'Click', 2, 4, '{click_boost_1}', '더블클릭 확률 +10%p', 'DoubleClickChance', 'Add', 0.1),
  ('click_boost_3', 'Click', 0, 5, '{click_boost_2,crit_power_2,double_click}', '클릭 피해 ×4', 'ClickDamage', 'Multiply', 4),
  ('auto_damage_1', 'Auto', -1, -1, '{start}', '자동 피해 +2', 'AutoDamage', 'Add', 2),
  ('auto_radius_1', 'Auto', -2, 0, '{auto_damage_1}', '자동 반경 +15%', 'AutoRadius', 'Percent', 0.15),
  ('auto_damage_2', 'Auto', -2, -2, '{auto_damage_1}', '자동 피해 +4', 'AutoDamage', 'Add', 4),
  ('auto_radius_2', 'Auto', -3, 1, '{auto_radius_1,crit_power_1}', '자동 반경 +15%', 'AutoRadius', 'Percent', 0.15),
  ('helper_1', 'Auto', -3, -1, '{auto_radius_1,auto_damage_2}', '보조 커서 +1', 'HelperCursors', 'Add', 1),
  ('auto_boost_1', 'Auto', -3, -3, '{auto_damage_2}', '자동 피해 ×2', 'AutoDamage', 'Multiply', 2),
  ('auto_speed_1', 'Auto', -4, 0, '{auto_radius_2,helper_1}', '자동 피해 간격 ×0.9', 'AutoInterval', 'Multiply', 0.9),
  ('auto_boost_2', 'Auto', -4, -2, '{helper_1,auto_boost_1}', '자동 피해 ×2.5', 'AutoDamage', 'Multiply', 2.5),
  ('chain_1', 'Auto', -4, -4, '{auto_boost_1}', '연쇄 삭제 피해 +5%', 'ChainDamageRatio', 'Add', 0.05),
  ('auto_boost_3', 'Auto', -5, -1, '{auto_speed_1,auto_boost_2}', '자동 피해 ×4', 'AutoDamage', 'Multiply', 4),
  ('time_1', 'Time', 1, -1, '{start}', '제한 시간 +5초', 'RunSeconds', 'Add', 5),
  ('clock_rate_1', 'Time', 2, 0, '{time_1}', '시계 등장률 +50%', 'ClockSpawnRate', 'Percent', 0.5),
  ('time_2', 'Time', 2, -2, '{time_1}', '제한 시간 +5초', 'RunSeconds', 'Add', 5),
  ('clock_power_1', 'Time', 3, 1, '{clock_rate_1,click_boost_1}', '시계 효과 +1초', 'ClockSeconds', 'Add', 1),
  ('level_time_1', 'Time', 3, -1, '{clock_rate_1,time_2}', '레벨업마다 +1초', 'LevelUpSeconds', 'Add', 1),
  ('popup_1', 'Time', 3, -3, '{time_2}', '팝업 피해·보상 +25%', 'PopupBonus', 'Add', 0.25),
  ('clock_rate_2', 'Time', 4, 0, '{clock_power_1,level_time_1}', '시계 등장률 +50%', 'ClockSpawnRate', 'Percent', 0.5),
  ('time_3', 'Time', 4, -2, '{level_time_1,popup_1}', '제한 시간 +10초', 'RunSeconds', 'Add', 10),
  ('popup_2', 'Time', 4, -4, '{popup_1}', '팝업 피해·보상 +25%', 'PopupBonus', 'Add', 0.25),
  ('time_4', 'Time', 5, -1, '{clock_rate_2,time_3}', '제한 시간 +10초', 'RunSeconds', 'Add', 10);

insert into public.game_config (key, value, description) values
  ('gridWidth', 16, '바탕화면 가로 칸 수'),
  ('gridHeight', 8, '바탕화면 세로 칸 수'),
  ('maxFiles', 20, '동시에 있을 수 있는 파일 수'),
  ('maxPopups', 2, '동시에 뜨는 광고 팝업 수'),
  ('baseFileHp', 10, '기본 파일 HP'),
  ('baseFileReward', 1, '기본 파일 보상 (MB)'),
  ('runSeconds', 60, '기본 제한 시간 (초)'),
  ('maxExtraSeconds', 30, '한 판에 늘릴 수 있는 최대 시간 (초)'),
  ('clickDamage', 2, '클릭 1회 피해'),
  ('critChance', 0.05, '치명타 확률'),
  ('critMultiplier', 2, '치명타 배율'),
  ('autoDamage', 2, '자동 피해 1회'),
  ('autoInterval', 0.5, '자동 피해 간격 (초)'),
  ('autoRadius', 1, '자동 피해 반경 (칸)'),
  ('helperDamageRatio', 0.5, '보조 커서 피해 비율'),
  ('helperRadius', 0.8, '보조 커서 반경 (칸)'),
  ('clockSeconds', 2, '시계 파일이 늘리는 시간 (초)'),
  ('levelBaseFiles', 8, '첫 레벨업에 필요한 파일 수'),
  ('levelGrowth', 1.5, '레벨마다 필요한 파일 수 증가율'),
  ('augmentChoices', 3, '레벨업 때 고르는 증강 수'),
  ('augmentMaxStacks', 3, '같은 증강 최대 중첩'),
  ('zipFileCount', 4, '압축 파일에서 나오는 파일 수'),
  ('virusInterval', 5, '바이러스 감염 간격 (초)'),
  ('virusRange', 3, '바이러스 감염 거리 (칸)'),
  ('infectedHpRatio', 0.5, '감염된 파일 HP 증가 비율'),
  ('chainRange', 1.5, '연쇄 삭제 거리 (칸)'),
  ('chainMaxDepth', 3, '연쇄 삭제가 이어지는 최대 횟수'),
  ('rampPerClick', 0.02, '연타 가속: 클릭마다 늘어나는 비율'),
  ('rampMax', 0.4, '연타 가속: 최대 비율'),
  ('rampResetSeconds', 0.5, '연타 가속이 풀리는 시간 (초)'),
  ('skillBaseCost', 10, '스킬 첫 노드 비용 (MB)'),
  ('skillCostGrowth', 1.5, '같은 갈래에서 찍을 때마다 비용 증가율');

insert into public.data_version (version) values (1);

-- 기획 테이블이 바뀔 때마다 버전을 올려 클라이언트가 새로 받게 한다
create schema private;

create function private.bump_data_version() returns trigger
language plpgsql security definer set search_path = '' as $$
begin
  update public.data_version set version = version + 1 where id;
  return null;
end $$;

do $$
declare
  t text;
begin
  foreach t in array array['programs', 'file_types', 'folders', 'augments', 'skill_nodes', 'game_config'] loop
    execute format('create trigger bump_version after insert or update or delete or truncate on public.%I
      for each statement execute function private.bump_data_version()', t);
  end loop;

  foreach t in array array['programs', 'file_types', 'folders', 'augments', 'skill_nodes', 'game_config', 'data_version'] loop
    execute format('alter table public.%I enable row level security', t);
    execute format('revoke all on public.%I from anon, authenticated', t);
    execute format('grant select on public.%I to authenticated', t);
    execute format('create policy "로그인한 유저는 읽기만" on public.%I for select to authenticated using (true)', t);
  end loop;
end $$;

-- 클라이언트의 default.json과 같은 모양으로 한 번에 내려준다
create view public.master_data with (security_invoker = true) as
select
  v.version,
  jsonb_build_object(
    'config', (select jsonb_object_agg(key, value) from public.game_config),
    'files', (select jsonb_agg(jsonb_build_object(
        'id', id, 'displayName', display_name, 'hp', hp, 'reward', reward,
        'width', width, 'height', height, 'requiredProgram', coalesce(required_program, '')) order by id)
      from public.file_types),
    'folders', (select jsonb_agg(jsonb_build_object(
        'id', id, 'displayName', display_name, 'hpMultiplier', hp_multiplier, 'rewardMultiplier', reward_multiplier,
        'spawnInterval', spawn_interval, 'requiredProgram', coalesce(required_program, ''), 'spawns', spawns) order by sort_order)
      from public.folders),
    'augments', (select jsonb_agg(jsonb_build_object(
        'id', id, 'displayName', display_name, 'description', description,
        'stat', stat, 'op', op, 'value', value) order by id)
      from public.augments),
    'skillNodes', (select jsonb_agg(jsonb_build_object(
        'id', id, 'branch', branch, 'x', x, 'y', y, 'links', links, 'displayName', display_name,
        'stat', stat, 'op', op, 'value', value, 'costMultiplier', cost_multiplier) order by id)
      from public.skill_nodes),
    'programs', (select jsonb_agg(jsonb_build_object(
        'id', id, 'displayName', display_name, 'description', description,
        'order', sort_order, 'cost', cost) order by sort_order)
      from public.programs)
  ) as data
from public.data_version v;

revoke all on public.master_data from anon, authenticated;
grant select on public.master_data to authenticated;
