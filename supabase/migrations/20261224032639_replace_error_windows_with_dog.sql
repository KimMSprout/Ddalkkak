-- 오류 창 폭격을 빼고 길잡이 강아지로 바꾼다. 비용과 위치는 그대로다.

delete from public.game_config where key in ('errorInterval', 'errorRadius', 'errorDamageRatio');
insert into public.game_config (key, value, description) values
  ('dogSpeed', 6, '강아지가 걷는 속도 (초당 칸)'),
  ('dogBiteRange', 0.5, '강아지가 파일을 물 수 있는 거리 (칸)'),
  ('dogDamageRatio', 1.5, '강아지가 한 번 무는 피해. 클릭 피해와 자동 피해의 합에 곱한다');

update public.skill_nodes set id = 'dog_1', display_name = '길잡이 강아지: 돌아다니며 가까운 파일을 물어뜯음', stat = 'DogBiteRate' where id = 'error_1';
update public.skill_nodes set id = 'dog_2', display_name = '강아지가 무는 속도 +60%', stat = 'DogBiteRate', op = 'Percent', value = 0.6 where id = 'error_2';
update public.skill_nodes set links = array_replace(links, 'error_1', 'dog_1') where 'error_1' = any (links);

-- 이미 오류 창을 산 유저는 같은 값의 강아지 노드를 가진 것으로 바꾼다
update public.player_profile
set skills = array_replace(array_replace(skills, 'error_1', 'dog_1'), 'error_2', 'dog_2')
where skills && array['error_1', 'error_2'];
