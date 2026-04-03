#!/bin/bash
set -e

psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" <<-EOSQL
    CREATE DATABASE hr_identity_db;
    CREATE DATABASE hr_user_db;
    CREATE DATABASE hr_fileupload_db;
    CREATE DATABASE hr_metadata_db;
EOSQL
