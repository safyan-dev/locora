-- Grants each service role ownership of its own schema objects.
-- Database-level ownership is set in 01-create-databases.sh.
DO $$
DECLARE
    service text;
    database_name text;
    role_name text;
BEGIN
    FOREACH service IN ARRAY ARRAY['identity', 'merchant', 'catalog', 'order', 'delivery']
    LOOP
        database_name := 'locora_' || service;
        role_name := 'locora_' || service || '_svc';

        EXECUTE format('GRANT ALL ON SCHEMA public TO %I', role_name);
        EXECUTE format('ALTER SCHEMA public OWNER TO %I', role_name);
        EXECUTE format('ALTER DATABASE %I OWNER TO %I', database_name, role_name);
    END LOOP;
END
$$;
