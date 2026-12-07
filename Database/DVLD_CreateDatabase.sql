/* =====================================================================
   DVLD - Driving & Vehicle License Department
   Full database creation script (schema + views + seed data).

   Run with:  sqlcmd -S . -E -i DVLD_CreateDatabase.sql
   WARNING: drops and re-creates the database [DVLD].
   Default login after running:  admin / admin123
   ===================================================================== */
USE master;
GO
IF DB_ID('DVLD') IS NOT NULL
BEGIN
    ALTER DATABASE DVLD SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE DVLD;
END
GO
CREATE DATABASE DVLD;
GO
USE DVLD;
GO

/* ------------------------- Lookup tables ------------------------- */
CREATE TABLE Countries (
    CountryID   INT IDENTITY(1,1) PRIMARY KEY,
    CountryName NVARCHAR(60) NOT NULL UNIQUE
);

CREATE TABLE ApplicationTypes (
    ApplicationTypeID    INT PRIMARY KEY,
    ApplicationTypeTitle NVARCHAR(150) NOT NULL,
    ApplicationFees      SMALLMONEY NOT NULL CHECK (ApplicationFees >= 0)
);

CREATE TABLE TestTypes (
    TestTypeID          INT PRIMARY KEY,
    TestTypeTitle       NVARCHAR(100) NOT NULL,
    TestTypeDescription NVARCHAR(500) NOT NULL,
    TestTypeFees        SMALLMONEY NOT NULL CHECK (TestTypeFees >= 0)
);

CREATE TABLE LicenseClasses (
    LicenseClassID        INT PRIMARY KEY,
    ClassName             NVARCHAR(50)  NOT NULL,
    ClassDescription      NVARCHAR(500) NOT NULL,
    MinimumAllowedAge     TINYINT  NOT NULL CHECK (MinimumAllowedAge BETWEEN 16 AND 100),
    DefaultValidityLength TINYINT  NOT NULL CHECK (DefaultValidityLength BETWEEN 1 AND 50),
    ClassFees             SMALLMONEY NOT NULL CHECK (ClassFees >= 0)
);

CREATE TABLE Settings (
    SettingKey   NVARCHAR(50)  PRIMARY KEY,
    SettingValue NVARCHAR(200) NOT NULL
);

/* ------------------------- People & Users ------------------------- */
CREATE TABLE People (
    PersonID             INT IDENTITY(1,1) PRIMARY KEY,
    NationalNo           NVARCHAR(20)  NOT NULL CONSTRAINT UQ_People_NationalNo UNIQUE,
    FirstName            NVARCHAR(20)  NOT NULL,
    SecondName           NVARCHAR(20)  NOT NULL,
    ThirdName            NVARCHAR(20)  NULL,
    LastName             NVARCHAR(20)  NOT NULL,
    DateOfBirth          DATE          NOT NULL,
    Gender               TINYINT       NOT NULL CHECK (Gender IN (0,1)),  -- 0 Male, 1 Female
    Address              NVARCHAR(500) NOT NULL,
    Phone                NVARCHAR(20)  NOT NULL,
    Email                NVARCHAR(50)  NULL,
    NationalityCountryID INT           NOT NULL REFERENCES Countries(CountryID),
    ImagePath            NVARCHAR(250) NULL
);

CREATE TABLE Users (
    UserID      INT IDENTITY(1,1) PRIMARY KEY,
    PersonID    INT NOT NULL CONSTRAINT UQ_Users_PersonID UNIQUE REFERENCES People(PersonID),
    UserName    NVARCHAR(20) NOT NULL CONSTRAINT UQ_Users_UserName UNIQUE,
    Password    NVARCHAR(64) NOT NULL,            -- SHA-256 hex
    IsActive    BIT NOT NULL DEFAULT 1,
    Permissions INT NOT NULL DEFAULT 0            -- bit flags, -1 = all
);

/* ------------------------- Applications ------------------------- */
CREATE TABLE Applications (
    ApplicationID     INT IDENTITY(1,1) PRIMARY KEY,
    ApplicantPersonID INT NOT NULL REFERENCES People(PersonID),
    ApplicationDate   DATETIME NOT NULL,
    ApplicationTypeID INT NOT NULL REFERENCES ApplicationTypes(ApplicationTypeID),
    ApplicationStatus TINYINT NOT NULL CHECK (ApplicationStatus IN (1,2,3)), -- 1 New, 2 Cancelled, 3 Completed
    LastStatusDate    DATETIME NOT NULL,
    PaidFees          SMALLMONEY NOT NULL,
    CreatedByUserID   INT NOT NULL REFERENCES Users(UserID)
);

CREATE TABLE LocalDrivingLicenseApplications (
    LocalDrivingLicenseApplicationID INT IDENTITY(1,1) PRIMARY KEY,
    ApplicationID  INT NOT NULL UNIQUE REFERENCES Applications(ApplicationID),
    LicenseClassID INT NOT NULL REFERENCES LicenseClasses(LicenseClassID)
);

CREATE TABLE TestAppointments (
    TestAppointmentID                INT IDENTITY(1,1) PRIMARY KEY,
    TestTypeID                       INT NOT NULL REFERENCES TestTypes(TestTypeID),
    LocalDrivingLicenseApplicationID INT NOT NULL REFERENCES LocalDrivingLicenseApplications(LocalDrivingLicenseApplicationID),
    AppointmentDate                  DATETIME NOT NULL,
    PaidFees                         SMALLMONEY NOT NULL,
    CreatedByUserID                  INT NOT NULL REFERENCES Users(UserID),
    CreatedDate                      DATETIME NOT NULL DEFAULT GETDATE(),
    IsLocked                         BIT NOT NULL DEFAULT 0,
    RetakeTestApplicationID          INT NULL REFERENCES Applications(ApplicationID)
);

CREATE TABLE Tests (
    TestID            INT IDENTITY(1,1) PRIMARY KEY,
    TestAppointmentID INT NOT NULL UNIQUE REFERENCES TestAppointments(TestAppointmentID),
    TestResult        BIT NOT NULL,              -- 1 Pass, 0 Fail
    Score             TINYINT NULL CHECK (Score BETWEEN 0 AND 100),
    Notes             NVARCHAR(500) NULL,
    CreatedByUserID   INT NOT NULL REFERENCES Users(UserID),
    CreatedDate       DATETIME NOT NULL DEFAULT GETDATE()
);

/* ------------------------- Drivers & Licenses ------------------------- */
CREATE TABLE Drivers (
    DriverID        INT IDENTITY(1,1) PRIMARY KEY,
    PersonID        INT NOT NULL UNIQUE REFERENCES People(PersonID),
    CreatedByUserID INT NOT NULL REFERENCES Users(UserID),
    CreatedDate     DATETIME NOT NULL
);

CREATE TABLE Licenses (
    LicenseID       INT IDENTITY(1,1) PRIMARY KEY,
    ApplicationID   INT NOT NULL REFERENCES Applications(ApplicationID),
    DriverID        INT NOT NULL REFERENCES Drivers(DriverID),
    LicenseClass    INT NOT NULL REFERENCES LicenseClasses(LicenseClassID),
    IssueDate       DATETIME NOT NULL,
    ExpirationDate  DATETIME NOT NULL,
    Notes           NVARCHAR(500) NULL,
    PaidFees        SMALLMONEY NOT NULL,
    IsActive        BIT NOT NULL,
    IssueReason     TINYINT NOT NULL CHECK (IssueReason IN (1,2,3,4)), -- 1 New, 2 Renew, 3 Replacement for Damaged, 4 Replacement for Lost
    CreatedByUserID INT NOT NULL REFERENCES Users(UserID)
);

CREATE TABLE DetainedLicenses (
    DetainID             INT IDENTITY(1,1) PRIMARY KEY,
    LicenseID            INT NOT NULL REFERENCES Licenses(LicenseID),
    DetainDate           DATETIME NOT NULL,
    FineFees             SMALLMONEY NOT NULL CHECK (FineFees >= 0),
    DetainReason         NVARCHAR(500) NOT NULL,
    CreatedByUserID      INT NOT NULL REFERENCES Users(UserID),
    IsReleased           BIT NOT NULL DEFAULT 0,
    ReleaseDate          DATETIME NULL,
    ReleasedByUserID     INT NULL REFERENCES Users(UserID),
    ReleaseApplicationID INT NULL REFERENCES Applications(ApplicationID)
);

CREATE TABLE InternationalLicenses (
    InternationalLicenseID    INT IDENTITY(1,1) PRIMARY KEY,
    ApplicationID             INT NOT NULL REFERENCES Applications(ApplicationID),
    DriverID                  INT NOT NULL REFERENCES Drivers(DriverID),
    IssuedUsingLocalLicenseID INT NOT NULL REFERENCES Licenses(LicenseID),
    IssueDate                 DATETIME NOT NULL,
    ExpirationDate            DATETIME NOT NULL,
    IsActive                  BIT NOT NULL,
    CreatedByUserID           INT NOT NULL REFERENCES Users(UserID)
);
GO

/* ------------------------- Views ------------------------- */
CREATE VIEW People_View AS
SELECT p.PersonID, p.NationalNo,
       p.FirstName, p.SecondName, ISNULL(p.ThirdName,'') AS ThirdName, p.LastName,
       CASE p.Gender WHEN 0 THEN 'Male' ELSE 'Female' END AS Gender,
       p.DateOfBirth, c.CountryName AS Nationality, p.Phone, ISNULL(p.Email,'') AS Email
FROM People p JOIN Countries c ON c.CountryID = p.NationalityCountryID;
GO

CREATE VIEW Users_View AS
SELECT u.UserID, u.PersonID,
       p.FirstName + ' ' + p.SecondName + ' ' + ISNULL(p.ThirdName + ' ','') + p.LastName AS FullName,
       u.UserName, u.IsActive
FROM Users u JOIN People p ON p.PersonID = u.PersonID;
GO

CREATE VIEW Applications_View AS
SELECT a.ApplicationID, at.ApplicationTypeTitle AS ApplicationType, p.NationalNo,
       p.FirstName + ' ' + p.SecondName + ' ' + ISNULL(p.ThirdName + ' ','') + p.LastName AS FullName,
       a.ApplicationDate, a.PaidFees,
       CASE a.ApplicationStatus WHEN 1 THEN 'New' WHEN 2 THEN 'Cancelled' ELSE 'Completed' END AS Status,
       a.LastStatusDate, u.UserName AS CreatedBy
FROM Applications a
JOIN ApplicationTypes at ON at.ApplicationTypeID = a.ApplicationTypeID
JOIN People p ON p.PersonID = a.ApplicantPersonID
JOIN Users u  ON u.UserID = a.CreatedByUserID;
GO

CREATE VIEW LocalDrivingLicenseApplications_View AS
SELECT l.LocalDrivingLicenseApplicationID AS LDLAppID, lc.ClassName, p.NationalNo,
       p.FirstName + ' ' + p.SecondName + ' ' + ISNULL(p.ThirdName + ' ','') + p.LastName AS FullName,
       a.ApplicationDate,
       (SELECT COUNT(DISTINCT ta.TestTypeID) FROM TestAppointments ta
          JOIN Tests t ON t.TestAppointmentID = ta.TestAppointmentID
         WHERE ta.LocalDrivingLicenseApplicationID = l.LocalDrivingLicenseApplicationID
           AND t.TestResult = 1) AS PassedTests,
       CASE a.ApplicationStatus WHEN 1 THEN 'New' WHEN 2 THEN 'Cancelled' ELSE 'Completed' END AS Status
FROM LocalDrivingLicenseApplications l
JOIN Applications a    ON a.ApplicationID = l.ApplicationID
JOIN LicenseClasses lc ON lc.LicenseClassID = l.LicenseClassID
JOIN People p          ON p.PersonID = a.ApplicantPersonID;
GO

CREATE VIEW Drivers_View AS
SELECT d.DriverID, d.PersonID, p.NationalNo,
       p.FirstName + ' ' + p.SecondName + ' ' + ISNULL(p.ThirdName + ' ','') + p.LastName AS FullName,
       d.CreatedDate,
       (SELECT COUNT(*) FROM Licenses l WHERE l.DriverID = d.DriverID AND l.IsActive = 1) AS ActiveLicenses
FROM Drivers d JOIN People p ON p.PersonID = d.PersonID;
GO

CREATE VIEW DetainedLicenses_View AS
SELECT dl.DetainID, dl.LicenseID, dl.DetainDate, dl.IsReleased, dl.FineFees, dl.ReleaseDate,
       p.NationalNo,
       p.FirstName + ' ' + p.SecondName + ' ' + ISNULL(p.ThirdName + ' ','') + p.LastName AS FullName,
       dl.ReleaseApplicationID, dl.DetainReason
FROM DetainedLicenses dl
JOIN Licenses l ON l.LicenseID = dl.LicenseID
JOIN Drivers d  ON d.DriverID = l.DriverID
JOIN People p   ON p.PersonID = d.PersonID;
GO

/* ------------------------- Seed data ------------------------- */
SET NOCOUNT ON;

-- Countries: copied from the old DVLDSystemDB when it exists, otherwise a default list.
IF DB_ID('DVLDSystemDB') IS NOT NULL
    EXEC('INSERT INTO DVLD.dbo.Countries (CountryName)
          SELECT DISTINCT LTRIM(RTRIM(CountryName)) FROM DVLDSystemDB.dbo.Countries
          WHERE LTRIM(RTRIM(ISNULL(CountryName,''''))) <> ''''');

IF NOT EXISTS (SELECT 1 FROM Countries)
INSERT INTO Countries (CountryName) VALUES
 (N'Afghanistan'),(N'Algeria'),(N'Argentina'),(N'Australia'),(N'Austria'),(N'Bahrain'),(N'Bangladesh'),
 (N'Belgium'),(N'Brazil'),(N'Canada'),(N'China'),(N'Comoros'),(N'Djibouti'),(N'Egypt'),(N'France'),
 (N'Germany'),(N'India'),(N'Indonesia'),(N'Iran'),(N'Iraq'),(N'Italy'),(N'Japan'),(N'Jordan'),
 (N'Kuwait'),(N'Lebanon'),(N'Libya'),(N'Malaysia'),(N'Mauritania'),(N'Mexico'),(N'Morocco'),
 (N'Netherlands'),(N'Nigeria'),(N'Oman'),(N'Pakistan'),(N'Palestine'),(N'Qatar'),(N'Russia'),
 (N'Saudi Arabia'),(N'Somalia'),(N'South Africa'),(N'Spain'),(N'Sudan'),(N'Sweden'),(N'Switzerland'),
 (N'Syria'),(N'Tunisia'),(N'Turkey'),(N'United Arab Emirates'),(N'United Kingdom'),(N'United States'),(N'Yemen');

INSERT INTO ApplicationTypes (ApplicationTypeID, ApplicationTypeTitle, ApplicationFees) VALUES
 (1, N'New Local Driving License Service', 5),
 (2, N'Renew Driving License Service', 10),
 (3, N'Replacement for a Lost Driving License', 20),
 (4, N'Replacement for a Damaged Driving License', 20),
 (5, N'Release Detained Driving License', 5),
 (6, N'New International License', 20),
 (7, N'Retake Test', 5);

INSERT INTO TestTypes (TestTypeID, TestTypeTitle, TestTypeDescription, TestTypeFees) VALUES
 (1, N'Vision Test',  N'Medical check of the applicant''s eyesight and fitness to drive.', 10),
 (2, N'Written (Theory) Test', N'Paper test on traffic rules and safe driving. Score out of 100.', 20),
 (3, N'Practical (Street) Test', N'Road test of the applicant''s control of the vehicle and compliance with traffic rules.', 30);

INSERT INTO LicenseClasses (LicenseClassID, ClassName, ClassDescription, MinimumAllowedAge, DefaultValidityLength, ClassFees) VALUES
 (1, N'Class 1 - Small Motorcycle',  N'Small motorcycles with low engine capacity and limited power.', 18, 5, 15),
 (2, N'Class 2 - Heavy Motorcycle',  N'Large and powerful motorcycles.', 21, 5, 30),
 (3, N'Class 3 - Ordinary driving license', N'Light vehicles and private cars.', 18, 10, 20),
 (4, N'Class 4 - Commercial',        N'Taxis and limousines.', 21, 10, 200),
 (5, N'Class 5 - Agricultural',      N'All agricultural vehicles (tractors, ploughing machines).', 21, 10, 50),
 (6, N'Class 6 - Small and medium bus', N'Small and medium buses.', 21, 10, 250),
 (7, N'Class 7 - Truck and heavy vehicle', N'Trucks and heavy vehicles such as large buses and lorries.', 21, 10, 300);

INSERT INTO Settings (SettingKey, SettingValue) VALUES
 (N'InternationalLicenseValidityYears', N'1');

-- Default administrator (password: admin123, stored as SHA-256 hex)
DECLARE @CountryID INT = (SELECT TOP 1 CountryID FROM Countries ORDER BY CASE WHEN CountryName = N'Jordan' THEN 0 ELSE 1 END, CountryID);
INSERT INTO People (NationalNo, FirstName, SecondName, ThirdName, LastName, DateOfBirth, Gender, Address, Phone, Email, NationalityCountryID)
VALUES (N'N1', N'System', N'Admin', NULL, N'User', '1990-01-01', 0, N'DVLD Head Office', N'0000000000', N'admin@dvld.local', @CountryID);

INSERT INTO Users (PersonID, UserName, Password, IsActive, Permissions)
VALUES (SCOPE_IDENTITY(), N'admin', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', 'admin123'), 2), 1, -1);
GO

PRINT 'DVLD database created successfully. Login: admin / admin123';
GO
