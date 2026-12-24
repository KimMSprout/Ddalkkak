-- 스킬트리의 폭주 갈래: 블루 스크린, 카드 폭포, 휴지통 블랙홀, 지뢰 찾기, 디스크 조각 모음.

insert into public.game_config (key, value, description) values
  ('blueScreenFiles', 100, '블루 스크린이 터지는 데 필요한 파괴 수'),
  ('blueScreenMinTargets', 6, '블루 스크린이 터질 때 화면에 있어야 하는 최소 파일 수'),
  ('cardCount', 3, '카드 폭포가 한 번에 던지는 카드 수'),
  ('cardMax', 9, '동시에 튀어 다니는 최대 카드 수'),
  ('cardRadius', 0.5, '카드의 피해 반경 (칸)'),
  ('cardGravity', 16, '카드의 중력 (초당 칸/초)'),
  ('cardBounce', 0.85, '카드가 바닥에서 튀어 오르는 비율'),
  ('cardDamageRatio', 1, '카드 피해. 클릭 피해에 곱한다'),
  ('binInterval', 12, '휴지통이 열리는 간격 (초)'),
  ('binRange', 5, '휴지통이 빨아들이는 거리 (칸)'),
  ('binTargets', 10, '휴지통이 한 번에 삼키는 최대 파일 수'),
  ('mineMax', 8, '동시에 놓이는 최대 지뢰 수'),
  ('mineFuseSeconds', 0.7, '지뢰가 터지기까지 걸리는 시간 (초)'),
  ('mineRadius', 1.5, '지뢰 폭발 반경 (칸)'),
  ('mineDamageRatio', 1.5, '지뢰 피해. 클릭 피해와 자동 피해의 합에 곱한다'),
  ('defragInterval', 10, '조각 모음 사이의 간격 (초)'),
  ('defragSeconds', 1.2, '막대가 화면을 훑는 시간 (초)'),
  ('defragHeight', 3, '막대의 높이 (칸)');

insert into public.skill_nodes (id, branch, x, y, links, display_name, stat, op, value, cost_multiplier) values
  ('card_1', 'Crash', -3, 5, '{crit_power_2}', '카드 폭포: 치명타가 나면 20% 확률로 카드가 튀어 나감', 'CardChance', 'Add', 0.2, 10),
  ('card_2', 'Crash', -4, 4, '{card_1}', '카드 폭포 확률 +15%p', 'CardChance', 'Add', 0.15, 10),
  ('mine_1', 'Crash', -4, 2, '{auto_radius_2}', '지뢰 찾기: 부순 파일이 10% 확률로 지뢰를 남김', 'MineChance', 'Add', 0.1, 10),
  ('mine_2', 'Crash', -5, 3, '{mine_1,card_2}', '지뢰가 남을 확률 +10%p', 'MineChance', 'Add', 0.1, 10),
  ('bin_1', 'Crash', 4, 2, '{clock_power_1}', '휴지통 블랙홀: 12초마다 휴지통이 몰려 있는 파일을 삼킴', 'BinDamage', 'Add', 4, 10),
  ('bin_2', 'Crash', 5, 3, '{bin_1,defrag_2}', '휴지통 블랙홀 피해 증가', 'BinDamage', 'Add', 4, 10),
  ('defrag_1', 'Crash', 3, 5, '{double_click}', '디스크 조각 모음: 10초마다 막대가 화면을 훑고 지나감', 'DefragDamage', 'Add', 2, 10),
  ('defrag_2', 'Crash', 4, 4, '{defrag_1}', '디스크 조각 모음 피해 증가', 'DefragDamage', 'Add', 2, 10),
  ('blue_1', 'Crash', -1, -5, '{dog_2}', '블루 스크린: 파일을 100개 부술 때마다 모든 파일에 큰 피해', 'BlueScreenDamage', 'Add', 5, 10),
  ('blue_2', 'Crash', 1, -5, '{blue_1}', '블루 스크린 피해 증가', 'BlueScreenDamage', 'Add', 5, 10);
