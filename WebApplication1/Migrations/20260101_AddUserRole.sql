-- Migration: AddUserRole
-- Add Role column to Users table
ALTER TABLE [Users] ADD [Role] NVARCHAR(50) NOT NULL DEFAULT 'User';

-- Create Initiatives table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Initiatives')
BEGIN
    CREATE TABLE [Initiatives](
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [Title] NVARCHAR(200) NOT NULL,
        [Description] NVARCHAR(MAX) NULL,
        [StartDate] DATETIME2 NOT NULL,
        [EndDate] DATETIME2 NULL,
        [Status] NVARCHAR(50) NOT NULL DEFAULT 'Draft',
        [CreatedByUserId] INT NOT NULL
    );
END

-- Create Participations table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Participations')
BEGIN
    CREATE TABLE [Participations](
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [InitiativeId] INT NOT NULL,
        [UserId] INT NOT NULL,
        [JoinedAt] DATETIME2 NOT NULL,
        [Status] NVARCHAR(50) NOT NULL DEFAULT 'Joined',
        CONSTRAINT FK_Participations_Initiatives FOREIGN KEY (InitiativeId) REFERENCES Initiatives (Id),
        CONSTRAINT FK_Participations_Users FOREIGN KEY (UserId) REFERENCES Users (Id)
    );
END
