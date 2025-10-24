CREATE DATABASE DB_CaroGame;
USE DB_CaroGame;
CREATE TABLE Users (
    UserID INT IDENTITY(1,1) PRIMARY KEY,
    Username NVARCHAR(50) UNIQUE NOT NULL,
    PasswordHash NVARCHAR(255) NOT NULL,
	GamesPlayed int NULL,
	GamesWon int NULL,
	DisplayName nvarchar(50) NOT NULL,
	Email nvarchar(100) NOT NULL,
);

TRUNCATE TABLE Users;
