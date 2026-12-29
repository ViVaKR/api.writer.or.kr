-- writer DB 권한 설정 (반드시 writer DB에서 postgres 계정으로 실행)
-- 비밀번호는 이 파일에 적지 않습니다. 필요하면 psql 의 \password 를 사용하세요.

-- 다른 DB에서 실행하면 즉시 중단
DO $$
BEGIN
  IF current_database() <> 'writer' THEN
    RAISE EXCEPTION 'writer DB가 아닙니다: %', current_database();
  END IF;
END $$;

BEGIN;

-- 0. 앱 계정은 최소 권한
ALTER ROLE writer NOSUPERUSER NOCREATEDB NOCREATEROLE;

-- 1. writer 소유 객체를 writer_master 로 이전
REASSIGN OWNED BY writer TO writer_master;

-- 2. DB 레벨 권한
REVOKE ALL ON DATABASE writer FROM PUBLIC;
GRANT CONNECT, TEMPORARY ON DATABASE writer TO writer;
GRANT ALL ON DATABASE writer TO writer_master;

-- 3. 현재 있는 모든 스키마
DO $$
DECLARE s text;
BEGIN
  FOR s IN
    SELECT nspname FROM pg_namespace
    WHERE nspname NOT LIKE 'pg\_%' AND nspname <> 'information_schema'
  LOOP
    EXECUTE format('GRANT USAGE ON SCHEMA %I TO writer', s);
    EXECUTE format('GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA %I TO writer', s);
    EXECUTE format('GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA %I TO writer', s);
    EXECUTE format('GRANT EXECUTE ON ALL FUNCTIONS IN SCHEMA %I TO writer', s);
  END LOOP;
END $$;

-- 4. 앞으로 writer_master 가 만들 객체
ALTER DEFAULT PRIVILEGES FOR ROLE writer_master GRANT USAGE ON SCHEMAS TO writer;
ALTER DEFAULT PRIVILEGES FOR ROLE writer_master GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO writer;
ALTER DEFAULT PRIVILEGES FOR ROLE writer_master GRANT USAGE, SELECT ON SEQUENCES TO writer;
ALTER DEFAULT PRIVILEGES FOR ROLE writer_master GRANT EXECUTE ON FUNCTIONS TO writer;

-- 5. public 스키마
REVOKE CREATE ON SCHEMA public FROM PUBLIC;
GRANT USAGE ON SCHEMA public TO writer;
-- master 가 DB 소유자가 아니어도 마이그레이션이 되도록 추가
GRANT USAGE, CREATE ON SCHEMA public TO writer_master;

-- postgis 시스템 테이블은 앱 계정은 읽기만
REVOKE INSERT, UPDATE, DELETE ON public.spatial_ref_sys FROM writer;

COMMIT;


-- ⨕ Get-Content -Raw writer-grants.sql |
--    kubectl exec -i -n vivabm-data postgres-0 -- sh -c 'psql -U "$POSTGRES_USER" -d writer -v ON_ERROR_STOP=1'

-- Success Resutl
-- DO
-- BEGIN
-- ALTER ROLE
-- REASSIGN OWNED
-- REVOKE
-- GRANT
-- GRANT
-- DO
-- ALTER DEFAULT PRIVILEGES
-- ALTER DEFAULT PRIVILEGES
-- ALTER DEFAULT PRIVILEGES
-- ALTER DEFAULT PRIVILEGES
-- REVOKE
-- GRANT
-- GRANT
-- REVOKE
-- COMMIT
