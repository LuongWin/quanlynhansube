#!/bin/sh
set -eu

tao_db_va_login() {
  ten="$1"
  mk_api="$2"
  mk_mig="$3"
  db="NhanSuMoi${ten}"
  tk_api="api_${ten}"
  tk_mig="migration_${ten}"

  /opt/mssql-tools18/bin/sqlcmd -S sqlserver -U sa -P "$MSSQL_SA_PASSWORD" -C -b \
    -v DB_NAME="$db" TK_API="$tk_api" TK_MIG="$tk_mig" MK_API="$mk_api" MK_MIG="$mk_mig" <<'EOF'
USE master;
GO
IF DB_ID(N'$(DB_NAME)') IS NULL EXEC('CREATE DATABASE [$(DB_NAME)]');
IF SUSER_ID(N'$(TK_API)') IS NULL CREATE LOGIN [$(TK_API)] WITH PASSWORD=N'$(MK_API)', CHECK_POLICY=ON;
IF SUSER_ID(N'$(TK_MIG)') IS NULL CREATE LOGIN [$(TK_MIG)] WITH PASSWORD=N'$(MK_MIG)', CHECK_POLICY=ON;
GO
USE [$(DB_NAME)];
GO
IF USER_ID(N'$(TK_API)') IS NULL CREATE USER [$(TK_API)] FOR LOGIN [$(TK_API)];
IF USER_ID(N'$(TK_MIG)') IS NULL CREATE USER [$(TK_MIG)] FOR LOGIN [$(TK_MIG)];
ALTER ROLE db_datareader ADD MEMBER [$(TK_API)];
ALTER ROLE db_datawriter ADD MEMBER [$(TK_API)];
ALTER ROLE db_owner ADD MEMBER [$(TK_MIG)];
GO
EOF
}

tao_db_va_login NhanSu   "$MAT_KHAU_API_NHANSU"   "$MAT_KHAU_MIGRATION_NHANSU"
tao_db_va_login NghiPhep "$MAT_KHAU_API_NGHIPHEP" "$MAT_KHAU_MIGRATION_NGHIPHEP"
tao_db_va_login DuAn     "$MAT_KHAU_API_DUAN"     "$MAT_KHAU_MIGRATION_DUAN"
tao_db_va_login ThongBao "$MAT_KHAU_API_THONGBAO" "$MAT_KHAU_MIGRATION_THONGBAO"
echo "Da khoi tao 4 database va 8 SQL login phan quyen thanh cong."
