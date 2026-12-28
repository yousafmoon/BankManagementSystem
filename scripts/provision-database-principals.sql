:ON ERROR EXIT

-- Hangfire and banking database principal provisioning.
-- Preflight is read-only and aborts on unexpected security state.
-- Requires SQLCMD environment-variable substitution and sqlcmd -b; do not use sqlcmd -X.
-- Set BANKING_LOGIN_REUSE_APPROVED=1 only after independently verifying the existing login
-- password and explicitly approving reuse; the script cannot verify an existing password.
-- SQLCMD substitution is textual: validate password inputs against the allow-list before
-- placing them in the process environment. The T-SQL checks below are defense in depth, not
-- an injection boundary for unvalidated SQLCMD input.
-- This script never changes contained-database authentication, an existing database's
-- containment, existing passwords, unexpected permissions, or existing database objects.

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @bankingDbPasswordInput nvarchar(max) = N'$(BANKING_DB_PASSWORD)';
DECLARE @hangfireDbPasswordInput nvarchar(max) = N'$(HANGFIRE_DB_PASSWORD)';
DECLARE @bankingDbPassword nvarchar(128);
DECLARE @hangfireDbPassword nvarchar(128);
DECLARE @createHangfireDbInput nvarchar(max) = N'$(CREATE_MISSING_HANGFIRE_DB)';
DECLARE @bankingLoginReuseApprovedInput nvarchar(max) = N'$(BANKING_LOGIN_REUSE_APPROVED)';
DECLARE @bankingLogin sysname = N'BankManagementApiLogin';
DECLARE @hangfireUser sysname = N'HangfireUser';
DECLARE @bankingDb sysname = N'BankManagementDB';
DECLARE @hangfireDb sysname = N'BankManagementHangfire';
DECLARE @stopProvisioning bit = 0;
DECLARE @sql nvarchar(max);
DECLARE @containedAuth int;

IF DATALENGTH(@bankingDbPasswordInput) / 2 NOT BETWEEN 32 AND 128
   OR PATINDEX(N'%[^A-Za-z0-9_-]%' COLLATE Latin1_General_100_BIN2,
			   @bankingDbPasswordInput COLLATE Latin1_General_100_BIN2) > 0
   OR @bankingDbPasswordInput COLLATE Latin1_General_100_BIN2 NOT LIKE N'%[A-Z]%'
   OR @bankingDbPasswordInput COLLATE Latin1_General_100_BIN2 NOT LIKE N'%[a-z]%'
   OR @bankingDbPasswordInput COLLATE Latin1_General_100_BIN2 NOT LIKE N'%[0-9]%'
   OR (CHARINDEX(N'_', @bankingDbPasswordInput) = 0 AND CHARINDEX(N'-', @bankingDbPasswordInput) = 0)
 BEGIN
	THROW 50011, 'BANKING_DB_PASSWORD must be 32-128 ASCII letters, digits, underscores, or hyphens and include uppercase, lowercase, digits, and at least one underscore or hyphen.', 1;
END;

IF DATALENGTH(@hangfireDbPasswordInput) / 2 NOT BETWEEN 32 AND 128
   OR PATINDEX(N'%[^A-Za-z0-9_-]%' COLLATE Latin1_General_100_BIN2,
			   @hangfireDbPasswordInput COLLATE Latin1_General_100_BIN2) > 0
   OR @hangfireDbPasswordInput COLLATE Latin1_General_100_BIN2 NOT LIKE N'%[A-Z]%'
   OR @hangfireDbPasswordInput COLLATE Latin1_General_100_BIN2 NOT LIKE N'%[a-z]%'
   OR @hangfireDbPasswordInput COLLATE Latin1_General_100_BIN2 NOT LIKE N'%[0-9]%'
   OR (CHARINDEX(N'_', @hangfireDbPasswordInput) = 0 AND CHARINDEX(N'-', @hangfireDbPasswordInput) = 0)
 BEGIN
	THROW 50012, 'HANGFIRE_DB_PASSWORD must be 32-128 ASCII letters, digits, underscores, or hyphens and include uppercase, lowercase, digits, and at least one underscore or hyphen.', 1;
END;

IF (DATALENGTH(@createHangfireDbInput) <> 2)
   OR @createHangfireDbInput COLLATE Latin1_General_100_BIN2 NOT IN (N'0', N'1')
BEGIN
	THROW 50013, 'CREATE_MISSING_HANGFIRE_DB must be exactly 0 or 1.', 1;
END;

IF (DATALENGTH(@bankingLoginReuseApprovedInput) <> 2)
   OR @bankingLoginReuseApprovedInput COLLATE Latin1_General_100_BIN2 NOT IN (N'0', N'1')
BEGIN
	THROW 50027, 'BANKING_LOGIN_REUSE_APPROVED must be exactly 0 or 1.', 1;
END;

SET @bankingDbPassword = CONVERT(nvarchar(128), @bankingDbPasswordInput);
SET @hangfireDbPassword = CONVERT(nvarchar(128), @hangfireDbPasswordInput);

SELECT @containedAuth = CAST(value_in_use AS int)
FROM sys.configurations
WHERE name = N'contained database authentication';

IF @containedAuth IS NULL OR @containedAuth <> 1
BEGIN
	PRINT 'STOP: contained database authentication is not enabled.';
	PRINT 'Required change: sp_configure ''contained database authentication'', 1; RECONFIGURE;';
	SET @stopProvisioning = 1;
END;

IF DB_ID(@bankingDb) IS NULL
BEGIN
	PRINT 'STOP: BankManagementDB does not exist; this script will not create or replace it.';
	SET @stopProvisioning = 1;
END;
ELSE
BEGIN
	DECLARE @bankingContainment tinyint;

	SELECT @bankingContainment = containment
	FROM sys.databases
	WHERE name = @bankingDb;

	IF @bankingContainment <> 0
	BEGIN
		PRINT 'STOP: BankManagementDB is contained. It must remain containment = NONE.';
		SET @stopProvisioning = 1;
	END;
END;

IF DB_ID(@hangfireDb) IS NULL
BEGIN
	IF @createHangfireDbInput COLLATE Latin1_General_100_BIN2 <> N'1'
	BEGIN
		PRINT 'STOP: BankManagementHangfire is absent and explicit CREATE_MISSING_HANGFIRE_DB=1 approval was not supplied.';
		SET @stopProvisioning = 1;
	END;
END;
ELSE
BEGIN
	DECLARE @hangfireContainment tinyint;

	SELECT @hangfireContainment = containment
	FROM sys.databases
	WHERE name = @hangfireDb;

	IF @hangfireContainment <> 1
	BEGIN
		PRINT 'STOP: BankManagementHangfire exists but is not PARTIAL. Required change: use containment = PARTIAL.';
		SET @stopProvisioning = 1;
	END;
END;

IF DB_ID(@bankingDb) IS NOT NULL
BEGIN
	SET @sql = N'USE ' + QUOTENAME(@bankingDb) + N';
	IF EXISTS
	(
		SELECT 1
		FROM sys.database_permissions AS permission
		WHERE permission.grantee_principal_id = DATABASE_PRINCIPAL_ID(N''public'')
		  AND permission.state IN (N''G'', N''W'', N''D'')
		  AND NOT (permission.class = 0 AND permission.permission_name = N''CONNECT'' AND permission.state = N''G'')
	)
		THROW 50014, ''Unexpected explicit GRANT, GRANT WITH GRANT OPTION, or DENY permission exists for public in BankManagementDB.'', 1;';
	EXEC (@sql);
END;

IF DB_ID(@hangfireDb) IS NOT NULL
BEGIN
	SET @sql = N'USE ' + QUOTENAME(@hangfireDb) + N';
	IF EXISTS
	(
		SELECT 1
		FROM sys.database_permissions AS permission
		WHERE permission.grantee_principal_id = DATABASE_PRINCIPAL_ID(N''public'')
		  AND permission.state IN (N''G'', N''W'', N''D'')
		  AND NOT (permission.class = 0 AND permission.permission_name = N''CONNECT'' AND permission.state = N''G'')
	)
		THROW 50015, ''Unexpected explicit GRANT, GRANT WITH GRANT OPTION, or DENY permission exists for public in BankManagementHangfire.'', 1;';
	EXEC (@sql);
END;

-- SQL Server's built-in public role is expected to have CONNECT SQL and VIEW ANY DATABASE grants.
-- Any other explicit server-level GRANT, GRANT WITH GRANT OPTION, or DENY is unexpected.
IF EXISTS
(
	SELECT 1
	FROM sys.server_permissions AS permission
	JOIN sys.server_principals AS publicRole
	  ON publicRole.principal_id = permission.grantee_principal_id
	WHERE publicRole.name = N'public'
	  AND permission.state IN ('G', 'W', 'D')
	  AND NOT
	  (
		  permission.state = 'G'
		  AND permission.class = 100
		  AND permission.permission_name IN (N'CONNECT SQL', N'VIEW ANY DATABASE')
	  )
)
BEGIN
	PRINT 'STOP: Unexpected explicit server-level GRANT, GRANT WITH GRANT OPTION, or DENY exists for public.';
	SET @stopProvisioning = 1;
END;

IF EXISTS
(
	SELECT 1
	FROM sys.server_principals
	WHERE name = @bankingLogin
	  AND is_disabled = 1
)
BEGIN
	PRINT 'STOP: BankManagementApiLogin already exists and is disabled. It was not enabled.';
	SET @stopProvisioning = 1;
END;

IF EXISTS
(
	SELECT 1
	FROM sys.server_principals
	WHERE name = @bankingLogin
	  AND (
		  type_desc <> N'SQL_LOGIN'
		  OR default_database_name <> @bankingDb
	  )
)
BEGIN
	PRINT 'STOP: BankManagementApiLogin has an unexpected login type or default database.';
	SET @stopProvisioning = 1;
END;

IF EXISTS
(
	SELECT 1
	FROM sys.sql_logins
	WHERE name = @bankingLogin
	  AND (is_policy_checked <> 1 OR is_expiration_checked <> 0)
)
BEGIN
	PRINT 'STOP: BankManagementApiLogin has unexpected CHECK_POLICY or CHECK_EXPIRATION settings.';
	SET @stopProvisioning = 1;
END;

IF EXISTS
(
	SELECT 1
	FROM sys.server_principals
	WHERE name = @bankingLogin
)
AND @bankingLoginReuseApprovedInput COLLATE Latin1_General_100_BIN2 <> N'1'
BEGIN
	PRINT 'STOP: BankManagementApiLogin already exists. Independently verify that BANKING_DB_PASSWORD matches its existing password and obtain explicit approval before setting BANKING_LOGIN_REUSE_APPROVED=1. The script cannot verify an existing login password and will not change it.';
	SET @stopProvisioning = 1;
END;

IF EXISTS
(
	SELECT 1
	FROM sys.server_role_members AS roleMember
	JOIN sys.server_principals AS loginPrincipal
	  ON loginPrincipal.principal_id = roleMember.member_principal_id
	WHERE loginPrincipal.name = @bankingLogin
)
BEGIN
	PRINT 'STOP: BankManagementApiLogin has server-role membership. No membership was removed.';
	SET @stopProvisioning = 1;
END;

IF EXISTS
(
	SELECT 1
	FROM sys.server_permissions AS permission
	JOIN sys.server_principals AS grantee
	  ON grantee.principal_id = permission.grantee_principal_id
	WHERE grantee.name = @bankingLogin
)
BEGIN
	PRINT 'STOP: BankManagementApiLogin has direct server permissions (GRANT or DENY). No permission was changed.';
	SET @stopProvisioning = 1;
END;

IF DB_ID(@bankingDb) IS NOT NULL
BEGIN
	SET @sql = N'USE ' + QUOTENAME(@bankingDb) + N';
	DECLARE @bankingStop bit = 0;
	DECLARE @bankingUserId int = DATABASE_PRINCIPAL_ID(N''' + @bankingLogin + N''');

	IF @bankingUserId IS NOT NULL
	AND NOT EXISTS
	(
		SELECT 1
		FROM sys.database_principals AS dbUser
		WHERE dbUser.principal_id = @bankingUserId
		  AND dbUser.sid = SUSER_SID(N''' + @bankingLogin + N''')
		  AND dbUser.authentication_type_desc = N''INSTANCE''
	)
	BEGIN
		PRINT ''STOP: Banking database user is not correctly mapped to its server login.'';
		SET @bankingStop = 1;
	END;

	IF EXISTS
	(
		SELECT 1
		FROM sys.database_principals AS mappedPrincipal
		WHERE mappedPrincipal.sid = SUSER_SID(N''' + @bankingLogin + N''')
		  AND mappedPrincipal.principal_id <> ISNULL(@bankingUserId, -1)
	)
	BEGIN
		PRINT ''STOP: Another principal in BankManagementDB maps to the banking login SID. No mapping was changed.'';
		SET @bankingStop = 1;
	END;

	IF EXISTS
	(
		SELECT 1
		FROM sys.database_role_members AS roleMember
		JOIN sys.database_principals AS rolePrincipal
		  ON rolePrincipal.principal_id = roleMember.role_principal_id
		WHERE roleMember.member_principal_id = @bankingUserId
		  AND rolePrincipal.name NOT IN (N''db_datareader'', N''db_datawriter'')
	)
	BEGIN
		PRINT ''STOP: Banking user has an unexpected database role membership. No membership was removed.'';
		SET @bankingStop = 1;
	END;

	IF EXISTS
	(
		SELECT 1
		FROM sys.database_permissions
		WHERE grantee_principal_id = @bankingUserId
	)
	BEGIN
		PRINT ''STOP: Banking user has direct database, schema, object, or column permissions (GRANT or DENY). No permission was changed.'';
		SET @bankingStop = 1;
	END;

	IF EXISTS
	(
		SELECT 1
		FROM sys.schemas
		WHERE principal_id = @bankingUserId
	)
	BEGIN
		PRINT ''STOP: Banking user owns a database schema. No ownership was changed.'';
		SET @bankingStop = 1;
	END;

	IF @bankingStop = 1
		THROW 50002, ''Provisioning stopped because banking database security requires review.'', 1;';

	EXEC (@sql);
END;

-- A complete database audit requires visibility of every database. sysadmin satisfies this
-- implicitly; otherwise VIEW ANY DATABASE must be granted before provisioning.
IF ISNULL(HAS_PERMS_BY_NAME(NULL, N'SERVER', N'VIEW ANY DATABASE'), 0) <> 1
BEGIN
	THROW 50024, 'Provisioning stopped: VIEW ANY DATABASE is required to audit database mappings and guest access completely.', 1;
END;

IF EXISTS (SELECT 1 FROM sys.server_principals WHERE name = @bankingLogin)
BEGIN
	DECLARE @bankingLoginSid varbinary(85) = SUSER_SID(@bankingLogin);
	DECLARE @databaseName sysname;
	DECLARE @mappingSql nvarchar(max);
	DECLARE @mappingStop bit = 0;

	-- Session-scoped audit results; SQL Server drops this temporary table when the connection closes.
	CREATE TABLE #BankingLoginMappings
	(
		DatabaseName sysname NOT NULL,
		PrincipalName sysname NOT NULL
	);

	DECLARE applicationDatabaseCursor CURSOR LOCAL FAST_FORWARD FOR
		SELECT name
		FROM sys.databases
		WHERE name <> @bankingDb;

	OPEN applicationDatabaseCursor;
	FETCH NEXT FROM applicationDatabaseCursor INTO @databaseName;

	WHILE @@FETCH_STATUS = 0
	BEGIN
		IF EXISTS
		(
			SELECT 1
			FROM sys.databases
			WHERE name = @databaseName
			  AND state <> 0
		)
		OR ISNULL(HAS_DBACCESS(@databaseName), 0) <> 1
		BEGIN
			PRINT 'STOP: Could not audit login mappings in database ' + QUOTENAME(@databaseName) + '.';
			SET @mappingStop = 1;
		END;
		ELSE
		BEGIN
			SET @mappingSql = N'INSERT INTO #BankingLoginMappings (DatabaseName, PrincipalName)
				SELECT N''' + REPLACE(@databaseName, N'''', N'''''') + N''', name
				FROM ' + QUOTENAME(@databaseName) + N'.sys.database_principals
				WHERE sid = @loginSid;';
			EXEC sys.sp_executesql @mappingSql, N'@loginSid varbinary(85)', @loginSid = @bankingLoginSid;
		END;

		FETCH NEXT FROM applicationDatabaseCursor INTO @databaseName;
	END;

	CLOSE applicationDatabaseCursor;
	DEALLOCATE applicationDatabaseCursor;

	IF EXISTS (SELECT 1 FROM #BankingLoginMappings)
	BEGIN
		SELECT DatabaseName, PrincipalName FROM #BankingLoginMappings;
		PRINT 'STOP: BankManagementApiLogin SID is mapped in another application database. No mapping was changed.';
		SET @mappingStop = 1;
	END;

	IF @mappingStop = 1
		THROW 50016, 'Provisioning stopped because application database login mappings require review.', 1;
END;

-- SQL Server documents GRANT CONNECT TO guest as enabling guest access and
-- REVOKE CONNECT FROM guest as disabling it. Audit model because it templates
-- newly created databases; exclude master, msdb, and tempdb as system exceptions.
-- Also audit every online user database, including BankManagementDB and
-- BankManagementHangfire when they exist. Never change grants.
DECLARE @guestDatabaseName sysname;
DECLARE @guestAuditSql nvarchar(max);
DECLARE @guestAuditStop bit = 0;

CREATE TABLE #GuestDatabaseConnectGrants
(
	DatabaseName sysname NOT NULL,
	Finding nvarchar(200) NOT NULL
);

DECLARE guestDatabaseCursor CURSOR LOCAL FAST_FORWARD FOR
	SELECT name
	FROM sys.databases
	WHERE database_id = DB_ID(N'model')
	   OR database_id > 4;

OPEN guestDatabaseCursor;
FETCH NEXT FROM guestDatabaseCursor INTO @guestDatabaseName;

WHILE @@FETCH_STATUS = 0
BEGIN
	IF EXISTS
	(
		SELECT 1
		FROM sys.databases
		WHERE name = @guestDatabaseName
		  AND state <> 0
	)
	OR ISNULL(HAS_DBACCESS(@guestDatabaseName), 0) <> 1
	BEGIN
		PRINT 'STOP: Could not audit guest CONNECT access in database ' + QUOTENAME(@guestDatabaseName) + '.';
		SET @guestAuditStop = 1;
	END;
	ELSE
	BEGIN
		SET @guestAuditSql = N'USE ' + QUOTENAME(@guestDatabaseName) + N';
			IF DATABASE_PRINCIPAL_ID(N''guest'') IS NULL
			BEGIN
				INSERT INTO #GuestDatabaseConnectGrants (DatabaseName, Finding)
				VALUES (@databaseName, N''guest principal metadata missing; access could not be verified'');
			END
			ELSE
			BEGIN
				DECLARE @guestCanConnect int;
				EXECUTE AS USER = N''guest'';
				SELECT @guestCanConnect = HAS_PERMS_BY_NAME(DB_NAME(), N''DATABASE'', N''CONNECT'');
				REVERT;

				IF @guestCanConnect IS NULL
				BEGIN
					INSERT INTO #GuestDatabaseConnectGrants (DatabaseName, Finding)
					VALUES (@databaseName, N''effective guest CONNECT permission could not be determined'');
				END
				ELSE IF @guestCanConnect = 1
				BEGIN
					INSERT INTO #GuestDatabaseConnectGrants (DatabaseName, Finding)
					VALUES (@databaseName, N''guest has effective database CONNECT permission'');
				END;
			END;';

		EXEC sys.sp_executesql
			@guestAuditSql,
			N'@databaseName sysname',
			@databaseName = @guestDatabaseName;
	END;

	FETCH NEXT FROM guestDatabaseCursor INTO @guestDatabaseName;
END;

CLOSE guestDatabaseCursor;
DEALLOCATE guestDatabaseCursor;

IF EXISTS (SELECT 1 FROM #GuestDatabaseConnectGrants)
BEGIN
	SELECT DatabaseName, Finding
	FROM #GuestDatabaseConnectGrants;
	PRINT 'STOP: Explicit guest CONNECT access or an incomplete guest audit was found. No permission was changed.';
	SET @guestAuditStop = 1;
END;

IF @guestAuditStop = 1
BEGIN
	THROW 50025, 'Provisioning stopped because guest database access requires review or a database could not be audited.', 1;
END;

IF DB_ID(@hangfireDb) IS NOT NULL
BEGIN
	SET @sql = N'USE ' + QUOTENAME(@hangfireDb) + N';
	DECLARE @hangfireStop bit = 0;
	DECLARE @hangfirePrincipalId int = DATABASE_PRINCIPAL_ID(N''HangfireUser'');

	IF @hangfirePrincipalId IS NOT NULL
	AND NOT EXISTS
	(
		SELECT 1
		FROM sys.database_principals
		WHERE principal_id = @hangfirePrincipalId
		  AND authentication_type_desc = N''DATABASE''
	)
	BEGIN
		PRINT ''STOP: HangfireUser exists but is not a contained database user.'';
		SET @hangfireStop = 1;
	END;

	IF @hangfirePrincipalId IS NOT NULL
	BEGIN
		PRINT ''STOP: HangfireUser already exists. This script cannot verify its password provenance or policy and will not reset, drop, recreate, or alter it. A DBA must manually review its authentication type, password-management/rotation record, grants, and schema ownership; any remediation requires separate approval.'';
		SET @hangfireStop = 1;
	END;

	IF @hangfirePrincipalId IS NOT NULL
	AND EXISTS
	(
		SELECT 1
		FROM sys.database_role_members AS roleMember
		JOIN sys.database_principals AS rolePrincipal
		  ON rolePrincipal.principal_id = roleMember.role_principal_id
		WHERE roleMember.member_principal_id = @hangfirePrincipalId
		  AND rolePrincipal.name <> N''public''
	)
	BEGIN
		PRINT ''STOP: HangfireUser has unexpected database-role membership. No membership was removed.'';
		SET @hangfireStop = 1;
	END;

	IF @hangfirePrincipalId IS NOT NULL
	AND EXISTS
	(
		SELECT 1
		FROM sys.database_permissions AS permission
		WHERE permission.grantee_principal_id = @hangfirePrincipalId
		  AND NOT
		  (
			  permission.class = 0
			  AND permission.permission_name = N''CREATE TABLE''
			  AND permission.state = N''G''
		  )
	)
	BEGIN
		PRINT ''STOP: HangfireUser has unexpected explicit GRANT, GRANT WITH GRANT OPTION, DENY, or REVOKE permissions at database, schema, object, or column scope.'';
		SET @hangfireStop = 1;
	END;

	IF EXISTS
	(
		SELECT 1
		FROM sys.schemas AS schemaInfo
		LEFT JOIN sys.database_principals AS schemaOwner
		  ON schemaOwner.principal_id = schemaInfo.principal_id
		WHERE schemaInfo.name = N''HangFire''
		  AND ISNULL(schemaOwner.name, N''<missing owner>'') <> N''HangfireUser''
	)
	BEGIN
		PRINT ''STOP: Existing HangFire schema has unexpected ownership. It will not be transferred.'';
		SET @hangfireStop = 1;
	END;

	IF EXISTS
	(
		SELECT 1
		FROM sys.schemas
		WHERE principal_id = @hangfirePrincipalId
		  AND name <> N''HangFire''
	)
	BEGIN
		PRINT ''STOP: HangfireUser owns an unexpected schema.'';
		SET @hangfireStop = 1;
	END;

	IF @hangfireStop = 1
		THROW 50001, ''Provisioning stopped because HangfireUser or HangFire schema security requires review.'', 1;';

	EXEC (@sql);
END;

IF @stopProvisioning = 1
BEGIN
	THROW 50000, 'Provisioning stopped because the database or principal state requires approval.', 1;
END;

BEGIN TRY
	-- Create the Hangfire database only when absent and explicitly approved.
	-- Existing databases are never altered or recreated.
	IF DB_ID(@hangfireDb) IS NULL
	BEGIN
		SET @sql = N'CREATE DATABASE ' + QUOTENAME(@hangfireDb) + N' CONTAINMENT = PARTIAL';
		EXEC (@sql);
	END;

	BEGIN TRANSACTION;

	-- Create the server login only when absent. Existing-login reuse requires independent
	-- password verification and explicit approval supplied through the preflight flag.
	IF NOT EXISTS
(
	SELECT 1
	FROM sys.server_principals
	WHERE name = @bankingLogin
)
BEGIN
	SET @sql = N'CREATE LOGIN ' + QUOTENAME(@bankingLogin)
		+ N' WITH PASSWORD = N''' + @bankingDbPassword
		+ N''', CHECK_POLICY = ON, CHECK_EXPIRATION = OFF, DEFAULT_DATABASE = '
		+ QUOTENAME(@bankingDb);
	EXEC (@sql);
END;
ELSE
BEGIN
	PRINT 'BankManagementApiLogin reuse was explicitly approved after independent password verification; existing password and enabled state were not changed.';
END;

-- Provision the banking database user and only add required roles.
SET @sql = N'USE ' + QUOTENAME(@bankingDb) + N';
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N''' + @bankingLogin + N''')
BEGIN
	CREATE USER ' + QUOTENAME(@bankingLogin) + N' FOR LOGIN ' + QUOTENAME(@bankingLogin) + N';
END;
IF NOT EXISTS
(
	SELECT 1
	FROM sys.database_role_members AS roleMember
	JOIN sys.database_principals AS rolePrincipal
	  ON rolePrincipal.principal_id = roleMember.role_principal_id
	JOIN sys.database_principals AS dbUser
	  ON dbUser.principal_id = roleMember.member_principal_id
	WHERE dbUser.name = N''' + @bankingLogin + N'''
	  AND rolePrincipal.name = N''db_datareader''
)
ALTER ROLE [db_datareader] ADD MEMBER ' + QUOTENAME(@bankingLogin) + N';
IF NOT EXISTS
(
	SELECT 1
	FROM sys.database_role_members AS roleMember
	JOIN sys.database_principals AS rolePrincipal
	  ON rolePrincipal.principal_id = roleMember.role_principal_id
	JOIN sys.database_principals AS dbUser
	  ON dbUser.principal_id = roleMember.member_principal_id
	WHERE dbUser.name = N''' + @bankingLogin + N'''
	  AND rolePrincipal.name = N''db_datawriter''
)
ALTER ROLE [db_datawriter] ADD MEMBER ' + QUOTENAME(@bankingLogin) + N';';
EXEC (@sql);

-- Contained-user CREATE USER supports PASSWORD but not CHECK_POLICY or CHECK_EXPIRATION options.
-- Use a cryptographically generated password meeting the validation above; do not claim login policy flags apply.
SET @sql = N'USE ' + QUOTENAME(@hangfireDb) + N';
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N''' + @hangfireUser + N''')
BEGIN
	CREATE USER ' + QUOTENAME(@hangfireUser) + N' WITH PASSWORD = N''' + @hangfireDbPassword + N''';
END;

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N''HangFire'')
BEGIN
	EXEC(N''CREATE SCHEMA [HangFire]'');
	ALTER AUTHORIZATION ON SCHEMA::[HangFire] TO ' + QUOTENAME(@hangfireUser) + N';
END;

IF NOT EXISTS
(
	SELECT 1
	FROM sys.database_permissions
	WHERE grantee_principal_id = DATABASE_PRINCIPAL_ID(N''' + @hangfireUser + N''')
	  AND class = 0
	  AND permission_name = N''CREATE TABLE''
	  AND state = N''G''
)
GRANT CREATE TABLE TO ' + QUOTENAME(@hangfireUser) + N';';
EXEC (@sql);

	IF NOT EXISTS
	(
		SELECT 1
		FROM sys.server_principals AS principal
		JOIN sys.sql_logins AS loginInfo
		  ON loginInfo.principal_id = principal.principal_id
		WHERE principal.name = @bankingLogin
		  AND principal.is_disabled = 0
		  AND principal.default_database_name = @bankingDb
		  AND loginInfo.is_policy_checked = 1
		  AND loginInfo.is_expiration_checked = 0
	)
		THROW 50003, 'Post-provisioning verification failed for BankManagementApiLogin.', 1;

	IF EXISTS
	(
		SELECT 1
		FROM sys.server_role_members AS roleMember
		JOIN sys.server_principals AS loginPrincipal
		  ON loginPrincipal.principal_id = roleMember.member_principal_id
		WHERE loginPrincipal.name = @bankingLogin
	)
		THROW 50017, 'Post-provisioning verification found an unexpected server-role membership for BankManagementApiLogin.', 1;

	IF EXISTS
	(
		SELECT 1
		FROM sys.server_permissions AS permission
		JOIN sys.server_principals AS grantee
		  ON grantee.principal_id = permission.grantee_principal_id
		WHERE grantee.name = @bankingLogin
	)
		THROW 50018, 'Post-provisioning verification found a direct server permission for BankManagementApiLogin.', 1;

	SET @sql = N'USE ' + QUOTENAME(@bankingDb) + N';
	IF NOT EXISTS
	(
		SELECT 1
		FROM sys.database_principals AS dbUser
		WHERE dbUser.name = N''' + @bankingLogin + N'''
		  AND dbUser.sid = SUSER_SID(N''' + @bankingLogin + N''')
		  AND dbUser.authentication_type_desc = N''INSTANCE''
	)
		THROW 50004, ''Post-provisioning verification failed for banking login SID mapping.'', 1;
	IF EXISTS
	(
		SELECT 1
		FROM sys.database_principals AS mappedPrincipal
		WHERE mappedPrincipal.sid = SUSER_SID(N''' + @bankingLogin + N''')
		  AND mappedPrincipal.name <> N''' + @bankingLogin + N'''
	)
		THROW 50019, ''Post-provisioning verification found another BankManagementDB principal mapped to the banking login SID.'', 1;
	IF EXISTS
	(
		SELECT 1
		FROM sys.database_role_members AS roleMember
		JOIN sys.database_principals AS rolePrincipal
		  ON rolePrincipal.principal_id = roleMember.role_principal_id
		WHERE roleMember.member_principal_id = DATABASE_PRINCIPAL_ID(N''' + @bankingLogin + N''')
		  AND rolePrincipal.name NOT IN (N''db_datareader'', N''db_datawriter'')
	)
		THROW 50020, ''Post-provisioning verification found an unexpected banking database role membership.'', 1;
	IF EXISTS
	(
		SELECT 1
		FROM sys.database_permissions
		WHERE grantee_principal_id = DATABASE_PRINCIPAL_ID(N''' + @bankingLogin + N''')
	)
		THROW 50021, ''Post-provisioning verification found direct banking database, schema, object, or column permissions.'', 1;
	IF EXISTS
	(
		SELECT 1
		FROM sys.schemas
		WHERE principal_id = DATABASE_PRINCIPAL_ID(N''' + @bankingLogin + N''')
	)
		THROW 50022, ''Post-provisioning verification found a schema owned by the banking user.'', 1;
	IF NOT EXISTS
	(
		SELECT 1
		FROM sys.database_role_members AS roleMember
		JOIN sys.database_principals AS rolePrincipal
		  ON rolePrincipal.principal_id = roleMember.role_principal_id
		WHERE roleMember.member_principal_id = DATABASE_PRINCIPAL_ID(N''' + @bankingLogin + N''')
		  AND rolePrincipal.name = N''db_datareader''
	)
		THROW 50005, ''Post-provisioning verification failed for db_datareader.'', 1;
	IF NOT EXISTS
	(
		SELECT 1
		FROM sys.database_role_members AS roleMember
		JOIN sys.database_principals AS rolePrincipal
		  ON rolePrincipal.principal_id = roleMember.role_principal_id
		WHERE roleMember.member_principal_id = DATABASE_PRINCIPAL_ID(N''' + @bankingLogin + N''')
		  AND rolePrincipal.name = N''db_datawriter''
	)
		THROW 50006, ''Post-provisioning verification failed for db_datawriter.'', 1;';
	EXEC (@sql);

	SET @sql = N'USE ' + QUOTENAME(@hangfireDb) + N';
	IF DB_NAME() <> N''' + @hangfireDb + N''' OR DATABASEPROPERTYEX(DB_NAME(), N''Containment'') <> N''PARTIAL''
		THROW 50007, ''Post-provisioning verification failed for Hangfire database containment.'', 1;
	DECLARE @hangfireGuestCanConnect int;
	EXECUTE AS USER = N''guest'';
	SELECT @hangfireGuestCanConnect = HAS_PERMS_BY_NAME(DB_NAME(), N''DATABASE'', N''CONNECT'');
	REVERT;
	IF @hangfireGuestCanConnect IS NULL OR @hangfireGuestCanConnect = 1
		THROW 50026, ''Post-provisioning verification found guest CONNECT enabled or unverifiable in BankManagementHangfire.'', 1;
	IF NOT EXISTS
	(
		SELECT 1
		FROM sys.database_principals
		WHERE name = N''' + @hangfireUser + N'''
		  AND authentication_type_desc = N''DATABASE''
	)
		THROW 50008, ''Post-provisioning verification failed for contained HangfireUser.'', 1;
	IF NOT EXISTS
	(
		SELECT 1
		FROM sys.schemas AS schemaInfo
		JOIN sys.database_principals AS schemaOwner
		  ON schemaOwner.principal_id = schemaInfo.principal_id
		WHERE schemaInfo.name = N''HangFire''
		  AND schemaOwner.name = N''HangfireUser''
	)
		THROW 50009, ''Post-provisioning verification failed for HangFire schema owner.'', 1;
	IF EXISTS
	(
		SELECT 1
		FROM sys.schemas
		WHERE principal_id = DATABASE_PRINCIPAL_ID(N''' + @hangfireUser + N''')
		  AND name <> N''HangFire''
	)
		THROW 50023, ''Post-provisioning verification found HangfireUser owns a schema other than HangFire.'', 1;
	IF NOT EXISTS
	(
		SELECT 1
		FROM sys.database_permissions
		WHERE grantee_principal_id = DATABASE_PRINCIPAL_ID(N''' + @hangfireUser + N''')
		  AND class = 0
		  AND permission_name = N''CREATE TABLE''
		  AND state = N''G''
	)
		THROW 50010, ''Post-provisioning verification failed for Hangfire CREATE TABLE grant.'', 1;';
	EXEC (@sql);

	COMMIT TRANSACTION;
	PRINT 'Provisioning completed and post-provisioning checks passed.';
	PRINT 'Run the separate permission/isolation verification before changing application configuration.';
END TRY
BEGIN CATCH
	IF XACT_STATE() <> 0
		ROLLBACK TRANSACTION;
	PRINT 'Provisioning failed. The transaction was rolled back where possible; a newly created empty database may remain. No success is reported.';
	THROW;
END CATCH;
