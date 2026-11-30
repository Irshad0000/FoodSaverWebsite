IF OBJECT_ID('dbo.Users', 'U') IS NULL
BEGIN
	CREATE TABLE dbo.Users
	(
		Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
		FullName NVARCHAR(200) NOT NULL,
		Email NVARCHAR(300) NOT NULL CONSTRAINT UQ_Users_Email UNIQUE,
		Phone NVARCHAR(60) NULL,
		Password NVARCHAR(400) NOT NULL,
		Role NVARCHAR(40) NOT NULL,
		Address NVARCHAR(500) NULL,
		ProfileImage NVARCHAR(600) NULL,
		JoinedOn DATETIME NOT NULL CONSTRAINT DF_Users_JoinedOn DEFAULT (GETDATE()),
		IsActive BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT (1)
	);
END
ELSE
BEGIN
	IF COL_LENGTH('dbo.Users', 'Address') IS NULL
		ALTER TABLE dbo.Users ADD Address NVARCHAR(500) NULL;

	IF COL_LENGTH('dbo.Users', 'ProfileImage') IS NULL
		ALTER TABLE dbo.Users ADD ProfileImage NVARCHAR(600) NULL;

	IF COL_LENGTH('dbo.Users', 'JoinedOn') IS NULL
		ALTER TABLE dbo.Users ADD JoinedOn DATETIME NOT NULL
			CONSTRAINT DF_Users_JoinedOn DEFAULT (GETDATE()) WITH VALUES;
	ELSE IF NOT EXISTS
	(
		SELECT 1
		FROM sys.default_constraints dc
		INNER JOIN sys.columns c ON c.object_id = dc.parent_object_id
			AND c.column_id = dc.parent_column_id
		WHERE dc.parent_object_id = OBJECT_ID('dbo.Users')
			AND c.name = 'JoinedOn'
	)
		ALTER TABLE dbo.Users ADD CONSTRAINT DF_Users_JoinedOn
			DEFAULT (GETDATE()) FOR JoinedOn;

	IF COL_LENGTH('dbo.Users', 'IsActive') IS NULL
		ALTER TABLE dbo.Users ADD IsActive BIT NOT NULL
			CONSTRAINT DF_Users_IsActive DEFAULT (1) WITH VALUES;
	ELSE IF NOT EXISTS
	(
		SELECT 1
		FROM sys.default_constraints dc
		INNER JOIN sys.columns c ON c.object_id = dc.parent_object_id
			AND c.column_id = dc.parent_column_id
		WHERE dc.parent_object_id = OBJECT_ID('dbo.Users')
			AND c.name = 'IsActive'
	)
		ALTER TABLE dbo.Users ADD CONSTRAINT DF_Users_IsActive
			DEFAULT (1) FOR IsActive;
END;
