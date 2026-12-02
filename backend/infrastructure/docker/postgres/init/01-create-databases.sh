#!/bin/bash
# Creates one database and one dedicated role per Locora service.
# Runs once, on first container start with an empty data directory.
set -euo pipefail

SERVICES=(identity merchant catalog order delivery)

for service in "${SERVICES[@]}"; do
  database="locora_${service}"
  role="locora_${service}_svc"
  upper_service="${service^^}"
  password_var="LOCORA_${upper_service}_DB_PASSWORD"
  role_password="${!password_var:-$POSTGRES_PASSWORD}"

  echo "Provisioning ${database} owned by ${role}"

  psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" <<-EOSQL
    SELECT 'CREATE ROLE ${role} LOGIN PASSWORD ''${role_password}'''
    WHERE NOT EXISTS (SELECT FROM pg_roles WHERE rolname = '${role}')\gexec

    SELECT 'CREATE DATABASE ${database} OWNER ${role}'
    WHERE NOT EXISTS (SELECT FROM pg_database WHERE datname = '${database}')\gexec

    REVOKE ALL ON DATABASE ${database} FROM PUBLIC;
    GRANT ALL PRIVILEGES ON DATABASE ${database} TO ${role};
EOSQL
done

echo "Locora databases provisioned."
