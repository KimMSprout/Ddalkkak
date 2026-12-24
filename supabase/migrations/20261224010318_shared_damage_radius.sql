-- 클릭과 자동 피해가 같은 반경을 쓰게 되어 설명을 고친다. 값은 그대로다.

update public.augments set description = '피해 반경 +25%' where id = 'big_pointer';
update public.skill_nodes set display_name = '피해 반경 +15%' where id in ('auto_radius_1', 'auto_radius_2');
update public.game_config set description = '피해 반경 (칸)' where key = 'autoRadius';
