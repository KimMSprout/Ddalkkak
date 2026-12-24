-- 스킬트리의 시스템 갈래: 오류 창 폭격, 대용량 파일, 정전기.

insert into public.game_config (key, value, description) values
  ('errorInterval', 5, '오류 창이 떨어지는 간격 (초)'),
  ('errorRadius', 1.5, '오류 창 피해 반경 (칸)'),
  ('errorDamageRatio', 3, '오류 창 피해. 클릭 피해와 자동 피해의 합에 곱한다'),
  ('staticTargets', 3, '정전기가 튀는 최대 파일 수'),
  ('staticRange', 4, '정전기가 한 번에 튀는 거리 (칸)'),
  ('staticDamageRatio', 0.6, '정전기 피해. 클릭 피해에 곱한다'),
  ('goldenRewardRatio', 5, '대용량 파일의 보상 배율');

insert into public.skill_nodes (id, branch, x, y, links, display_name, stat, op, value, cost_multiplier) values
  ('error_1', 'System', 0, -2, '{start}', '오류 창 폭격: 5초마다 오류 창이 떨어져 주변 파일에 피해', 'ErrorWindows', 'Add', 1, 5),
  ('golden_1', 'System', -1, -3, '{error_1}', '대용량 파일: 3% 확률로 용량을 5배 주는 금색 파일 등장', 'GoldenFileChance', 'Add', 0.03, 5),
  ('static_1', 'System', 1, -3, '{error_1}', '정전기: 클릭하면 20% 확률로 가까운 파일 3개에 전기가 튐', 'StaticChance', 'Add', 0.2, 5),
  ('error_2', 'System', 0, -4, '{golden_1,static_1}', '오류 창 +1개', 'ErrorWindows', 'Add', 1, 5),
  ('golden_2', 'System', -2, -4, '{golden_1}', '대용량 파일 확률 +3%p', 'GoldenFileChance', 'Add', 0.03, 5),
  ('static_2', 'System', 2, -4, '{static_1}', '정전기 확률 +15%p', 'StaticChance', 'Add', 0.15, 5);
