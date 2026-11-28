IF OBJECT_ID('dbo.trg_Users_Delete', 'TR') IS NOT NULL
	DROP TRIGGER dbo.trg_Users_Delete;
GO

IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Donations_ClaimedByNGO')
	ALTER TABLE dbo.Donations DROP CONSTRAINT FK_Donations_ClaimedByNGO;
GO

IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Donations_Donor')
	ALTER TABLE dbo.Donations DROP CONSTRAINT FK_Donations_Donor;
GO

IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Notifications_User')
	ALTER TABLE dbo.Notifications DROP CONSTRAINT FK_Notifications_User;
GO

IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Requests_RequestedByUser')
	ALTER TABLE dbo.Requests DROP CONSTRAINT FK_Requests_RequestedByUser;
GO

ALTER TABLE dbo.Donations ADD CONSTRAINT FK_Donations_ClaimedByNGO
	FOREIGN KEY (ClaimedByNGOId) REFERENCES dbo.Users(Id);
GO

ALTER TABLE dbo.Donations ADD CONSTRAINT FK_Donations_Donor
	FOREIGN KEY (DonorId) REFERENCES dbo.Users(Id);
GO

ALTER TABLE dbo.Notifications ADD CONSTRAINT FK_Notifications_User
	FOREIGN KEY (UserId) REFERENCES dbo.Users(Id);
GO

ALTER TABLE dbo.Requests ADD CONSTRAINT FK_Requests_RequestedByUser
	FOREIGN KEY (RequestedByUserId) REFERENCES dbo.Users(Id);
GO

CREATE TRIGGER dbo.trg_Users_Delete
ON dbo.Users
INSTEAD OF DELETE
AS
BEGIN
	SET NOCOUNT ON;

	UPDATE d
	SET ClaimedByNGOId = NULL
	FROM dbo.Donations d
	INNER JOIN deleted x ON d.ClaimedByNGOId = x.Id;

	DELETE n
	FROM dbo.Notifications n
	INNER JOIN deleted x ON n.UserId = x.Id;

	DELETE r
	FROM dbo.Requests r
	INNER JOIN deleted x ON r.RequestedByUserId = x.Id;

	DELETE d
	FROM dbo.Donations d
	INNER JOIN deleted x ON d.DonorId = x.Id;

	DELETE u
	FROM dbo.Users u
	INNER JOIN deleted x ON u.Id = x.Id;
END;
GO
