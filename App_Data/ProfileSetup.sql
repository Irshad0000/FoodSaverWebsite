IF OBJECT_ID('dbo.Users', 'U') IS NULL
BEGIN
	CREATE TABLE dbo.Users
	(
		Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
		Email NVARCHAR(300) NOT NULL CONSTRAINT UQ_Users_Email UNIQUE,
		Password NVARCHAR(400) NOT NULL,
		Role NVARCHAR(40) NOT NULL,
		JoinedOn DATETIME NOT NULL CONSTRAINT DF_Users_JoinedOn DEFAULT (GETDATE()),
		IsActive BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT (1)
	);
END;

IF OBJECT_ID('dbo.Profiles', 'U') IS NULL
BEGIN
	CREATE TABLE dbo.Profiles
	(
		UserId INT NOT NULL CONSTRAINT PK_Profiles PRIMARY KEY,
		FullName NVARCHAR(200) NOT NULL,
		Phone NVARCHAR(60) NULL,
		Address NVARCHAR(500) NULL,
		ProfileImage NVARCHAR(600) NULL,
		CONSTRAINT FK_Profiles_Users FOREIGN KEY (UserId)
			REFERENCES dbo.Users(Id) ON DELETE CASCADE
	);
END;

IF COL_LENGTH('dbo.Users', 'FullName') IS NOT NULL
	AND COL_LENGTH('dbo.Users', 'Phone') IS NOT NULL
	AND COL_LENGTH('dbo.Users', 'Address') IS NOT NULL
	AND COL_LENGTH('dbo.Users', 'ProfileImage') IS NOT NULL
BEGIN
	EXEC sp_executesql N'
		INSERT INTO dbo.Profiles (UserId, FullName, Phone, Address, ProfileImage)
		SELECT u.Id, u.FullName, u.Phone, u.Address, u.ProfileImage
		FROM dbo.Users u
		WHERE NOT EXISTS
		(
			SELECT 1 FROM dbo.Profiles p WHERE p.UserId = u.Id
		);';
END;

IF COL_LENGTH('dbo.Users', 'ProfileImage') IS NOT NULL
	EXEC sp_executesql N'ALTER TABLE dbo.Users DROP COLUMN ProfileImage';

IF COL_LENGTH('dbo.Users', 'Address') IS NOT NULL
	EXEC sp_executesql N'ALTER TABLE dbo.Users DROP COLUMN Address';

IF COL_LENGTH('dbo.Users', 'Phone') IS NOT NULL
	EXEC sp_executesql N'ALTER TABLE dbo.Users DROP COLUMN Phone';

IF COL_LENGTH('dbo.Users', 'FullName') IS NOT NULL
	EXEC sp_executesql N'ALTER TABLE dbo.Users DROP COLUMN FullName';

IF OBJECT_ID('dbo.PasswordResetTokens', 'U') IS NULL
BEGIN
	CREATE TABLE dbo.PasswordResetTokens
	(
		UserId INT NOT NULL CONSTRAINT PK_PasswordResetTokens PRIMARY KEY,
		TokenHash BINARY(32) NOT NULL CONSTRAINT UQ_PasswordResetTokens_TokenHash UNIQUE,
		ExpiresAtUtc DATETIME2(0) NOT NULL,
		UsedAtUtc DATETIME2(0) NULL,
		VerifiedAtUtc DATETIME2(0) NULL,
		CreatedAtUtc DATETIME2(0) NOT NULL CONSTRAINT DF_PasswordResetTokens_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
		CONSTRAINT FK_PasswordResetTokens_Users FOREIGN KEY (UserId)
			REFERENCES dbo.Users(Id) ON DELETE CASCADE
	);
END;

IF COL_LENGTH('dbo.PasswordResetTokens', 'VerifiedAtUtc') IS NULL
	ALTER TABLE dbo.PasswordResetTokens ADD VerifiedAtUtc DATETIME2(0) NULL;
