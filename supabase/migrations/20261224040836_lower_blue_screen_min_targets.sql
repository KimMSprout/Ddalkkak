-- 스킬을 많이 찍으면 화면에 파일이 6개까지 모이지 않아 블루 스크린이 오래 터지지 않았다.
update public.game_config set value = 3 where key = 'blueScreenMinTargets';
