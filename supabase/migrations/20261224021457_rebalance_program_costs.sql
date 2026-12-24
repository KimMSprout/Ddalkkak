-- 바탕화면에 오래 머무는 구간을 줄이고, 그만큼을 다운로드 폴더로 옮긴다.

update public.programs set cost = 500 where id = 'download_manager';
update public.programs set cost = 8000 where id = 'antivirus';
update public.programs set cost = 30000 where id = 'admin_rights';
