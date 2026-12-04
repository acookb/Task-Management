PRAGMA foreign_keys = ON;

CREATE TABLE IF NOT EXISTS Users (
    Id TEXT NOT NULL PRIMARY KEY,
    Username TEXT NOT NULL COLLATE NOCASE,
    PasswordHash TEXT NOT NULL,
    Email TEXT NOT NULL COLLATE NOCASE,
    CreatedAt TEXT NOT NULL,
    CONSTRAINT UQ_Users_Username UNIQUE (Username),
    CONSTRAINT UQ_Users_Email UNIQUE (Email)
);

CREATE TABLE IF NOT EXISTS Tasks (
    Id TEXT NOT NULL PRIMARY KEY,
    UserId TEXT NOT NULL,
    Title TEXT NOT NULL,
    Description TEXT NULL,
    Status TEXT NOT NULL,
    DueDate TEXT NULL,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT NOT NULL,
    CONSTRAINT FK_Tasks_Users FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE,
    CONSTRAINT CK_Tasks_Status CHECK (Status IN ('Todo', 'InProgress', 'Done'))
);

CREATE INDEX IF NOT EXISTS IX_Tasks_UserId ON Tasks(UserId);

CREATE TABLE IF NOT EXISTS RefreshTokens (
    Id TEXT NOT NULL PRIMARY KEY,
    UserId TEXT NOT NULL,
    TokenHash TEXT NOT NULL,
    ExpiresAt TEXT NOT NULL,
    CreatedAt TEXT NOT NULL,
    RevokedAt TEXT NULL,
    ReplacedByTokenId TEXT NULL,
    CONSTRAINT FK_RefreshTokens_Users FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE,
    CONSTRAINT UQ_RefreshTokens_TokenHash UNIQUE (TokenHash)
);

CREATE INDEX IF NOT EXISTS IX_RefreshTokens_UserId ON RefreshTokens(UserId);
