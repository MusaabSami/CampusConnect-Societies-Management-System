IF DB_ID('SocietiesManagementDB') IS NULL
    CREATE DATABASE SocietiesManagementDB;
GO

USE SocietiesManagementDB;
GO

IF OBJECT_ID('dbo.AuditLogs', 'U') IS NOT NULL DROP TABLE dbo.AuditLogs;
IF OBJECT_ID('dbo.Feedback', 'U') IS NOT NULL DROP TABLE dbo.Feedback;
IF OBJECT_ID('dbo.Announcements', 'U') IS NOT NULL DROP TABLE dbo.Announcements;
IF OBJECT_ID('dbo.Tasks', 'U') IS NOT NULL DROP TABLE dbo.Tasks;
IF OBJECT_ID('dbo.EventRegistrations', 'U') IS NOT NULL DROP TABLE dbo.EventRegistrations;
IF OBJECT_ID('dbo.Events', 'U') IS NOT NULL DROP TABLE dbo.Events;
IF OBJECT_ID('dbo.SocietyMemberships', 'U') IS NOT NULL DROP TABLE dbo.SocietyMemberships;
IF OBJECT_ID('dbo.Societies', 'U') IS NOT NULL DROP TABLE dbo.Societies;
IF OBJECT_ID('dbo.Students', 'U') IS NOT NULL DROP TABLE dbo.Students;
IF OBJECT_ID('dbo.Users', 'U') IS NOT NULL DROP TABLE dbo.Users;
GO

-- Users stores login identity and role-based access information.
CREATE TABLE dbo.Users
(
    UserId INT IDENTITY(1,1) PRIMARY KEY,
    FullName NVARCHAR(100) NOT NULL,
    Email NVARCHAR(120) NOT NULL UNIQUE,
    PasswordHash CHAR(64) NOT NULL,
    Role NVARCHAR(20) NOT NULL CHECK (Role IN ('Student', 'SocietyHead', 'Admin')),
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Users_Status DEFAULT 'Active'
        CHECK (Status IN ('Active', 'Suspended')),
    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT SYSUTCDATETIME()
);
GO

-- Students extends Users with university registration information.
CREATE TABLE dbo.Students
(
    StudentId INT PRIMARY KEY,
    RegistrationNo NVARCHAR(40) NOT NULL UNIQUE,
    Department NVARCHAR(80) NOT NULL,
    Semester INT NOT NULL CHECK (Semester BETWEEN 1 AND 12),
    CONSTRAINT FK_Students_Users FOREIGN KEY (StudentId)
        REFERENCES dbo.Users(UserId) ON DELETE CASCADE
);
GO

-- Societies stores society profile data and administrative approval state.
CREATE TABLE dbo.Societies
(
    SocietyId INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL UNIQUE,
    Category NVARCHAR(60) NOT NULL,
    Description NVARCHAR(500) NULL,
    HeadUserId INT NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Societies_Status DEFAULT 'Pending'
        CHECK (Status IN ('Pending', 'Approved', 'Suspended', 'Deleted')),
    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Societies_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_Societies_Head FOREIGN KEY (HeadUserId)
        REFERENCES dbo.Users(UserId)
);
GO

-- SocietyMemberships prevents duplicate society applications per student.
CREATE TABLE dbo.SocietyMemberships
(
    MembershipId INT IDENTITY(1,1) PRIMARY KEY,
    SocietyId INT NOT NULL,
    StudentId INT NOT NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Memberships_Status DEFAULT 'Pending'
        CHECK (Status IN ('Pending', 'Approved', 'Rejected', 'Removed')),
    AppliedAt DATETIME2 NOT NULL CONSTRAINT DF_Memberships_AppliedAt DEFAULT SYSUTCDATETIME(),
    DecidedAt DATETIME2 NULL,
    CONSTRAINT FK_Memberships_Societies FOREIGN KEY (SocietyId)
        REFERENCES dbo.Societies(SocietyId),
    CONSTRAINT FK_Memberships_Students FOREIGN KEY (StudentId)
        REFERENCES dbo.Users(UserId),
    CONSTRAINT UQ_Memberships UNIQUE (SocietyId, StudentId)
);
GO

-- Events stores society event requests and approval workflow state.
CREATE TABLE dbo.Events
(
    EventId INT IDENTITY(1,1) PRIMARY KEY,
    SocietyId INT NOT NULL,
    Title NVARCHAR(120) NOT NULL,
    Description NVARCHAR(700) NULL,
    Venue NVARCHAR(120) NOT NULL,
    StartDateTime DATETIME2 NOT NULL,
    EndDateTime DATETIME2 NOT NULL,
    Capacity INT NOT NULL CHECK (Capacity > 0),
    Status NVARCHAR(30) NOT NULL CONSTRAINT DF_Events_Status DEFAULT 'PendingApproval'
        CHECK (Status IN ('PendingApproval', 'Approved', 'Rejected', 'Cancelled')),
    CreatedByUserId INT NOT NULL,
    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Events_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_Events_Societies FOREIGN KEY (SocietyId)
        REFERENCES dbo.Societies(SocietyId),
    CONSTRAINT FK_Events_Creator FOREIGN KEY (CreatedByUserId)
        REFERENCES dbo.Users(UserId),
    CONSTRAINT CK_Events_Time CHECK (EndDateTime > StartDateTime)
);
GO

-- EventRegistrations stores online registration records and generated tickets.
CREATE TABLE dbo.EventRegistrations
(
    RegistrationId INT IDENTITY(1,1) PRIMARY KEY,
    EventId INT NOT NULL,
    StudentId INT NOT NULL,
    TicketCode NVARCHAR(40) NOT NULL UNIQUE,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_EventRegs_Status DEFAULT 'Registered'
        CHECK (Status IN ('Registered', 'Cancelled', 'Attended')),
    RegisteredAt DATETIME2 NOT NULL CONSTRAINT DF_EventRegs_RegisteredAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_EventRegs_Events FOREIGN KEY (EventId)
        REFERENCES dbo.Events(EventId),
    CONSTRAINT FK_EventRegs_Students FOREIGN KEY (StudentId)
        REFERENCES dbo.Users(UserId),
    CONSTRAINT UQ_EventRegs UNIQUE (EventId, StudentId)
);
GO

-- Tasks supports internal coordination between society heads and members.
CREATE TABLE dbo.Tasks
(
    TaskId INT IDENTITY(1,1) PRIMARY KEY,
    SocietyId INT NOT NULL,
    Title NVARCHAR(120) NOT NULL,
    Description NVARCHAR(700) NULL,
    AssignedToUserId INT NOT NULL,
    AssignedByUserId INT NOT NULL,
    DueDate DATETIME2 NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Tasks_Status DEFAULT 'Open'
        CHECK (Status IN ('Open', 'InProgress', 'Done', 'Cancelled')),
    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Tasks_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_Tasks_Societies FOREIGN KEY (SocietyId)
        REFERENCES dbo.Societies(SocietyId),
    CONSTRAINT FK_Tasks_AssignedTo FOREIGN KEY (AssignedToUserId)
        REFERENCES dbo.Users(UserId),
    CONSTRAINT FK_Tasks_AssignedBy FOREIGN KEY (AssignedByUserId)
        REFERENCES dbo.Users(UserId)
);
GO

-- Announcements supports both university-wide and society-specific notices.
CREATE TABLE dbo.Announcements
(
    AnnouncementId INT IDENTITY(1,1) PRIMARY KEY,
    SocietyId INT NULL,
    Title NVARCHAR(120) NOT NULL,
    Body NVARCHAR(1000) NOT NULL,
    CreatedByUserId INT NOT NULL,
    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Announcements_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_Announcements_Societies FOREIGN KEY (SocietyId)
        REFERENCES dbo.Societies(SocietyId),
    CONSTRAINT FK_Announcements_Creator FOREIGN KEY (CreatedByUserId)
        REFERENCES dbo.Users(UserId)
);
GO

-- Feedback stores event ratings and comments from registered students.
CREATE TABLE dbo.Feedback
(
    FeedbackId INT IDENTITY(1,1) PRIMARY KEY,
    EventId INT NOT NULL,
    StudentId INT NOT NULL,
    Rating INT NOT NULL CHECK (Rating BETWEEN 1 AND 5),
    Comments NVARCHAR(700) NULL,
    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Feedback_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_Feedback_Events FOREIGN KEY (EventId)
        REFERENCES dbo.Events(EventId),
    CONSTRAINT FK_Feedback_Students FOREIGN KEY (StudentId)
        REFERENCES dbo.Users(UserId),
    CONSTRAINT UQ_Feedback UNIQUE (EventId, StudentId)
);
GO

-- AuditLogs records important actions for administrative monitoring.
CREATE TABLE dbo.AuditLogs
(
    AuditLogId INT IDENTITY(1,1) PRIMARY KEY,
    UserId INT NULL,
    ActionName NVARCHAR(80) NOT NULL,
    Details NVARCHAR(1000) NULL,
    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_AuditLogs_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_AuditLogs_Users FOREIGN KEY (UserId)
        REFERENCES dbo.Users(UserId)
);
GO

CREATE INDEX IX_Memberships_Student ON dbo.SocietyMemberships(StudentId, Status);
CREATE INDEX IX_Events_StatusStart ON dbo.Events(Status, StartDateTime);
CREATE INDEX IX_EventRegs_Student ON dbo.EventRegistrations(StudentId, Status);
CREATE INDEX IX_Tasks_AssignedTo ON dbo.Tasks(AssignedToUserId, Status);
GO

INSERT INTO dbo.Users(FullName, Email, PasswordHash, Role, Status)
VALUES
('System Admin', 'admin@sms.local', '240be518fabd2724ddb6f04eeb1da5967448d7e831c08c8fa822809f74c720a9', 'Admin', 'Active'),
('Ali Student', 'student@sms.local', '703b0a3d6ad75b649a28adde7d83c6251da457549263bc7ff45ec709b0a8448b', 'Student', 'Active'),
('Sara Head', 'head@sms.local', '7fb69d64d085e299af365f6783a4f0e3c77b6fd4bf14febdb3af8ba0416f777d', 'SocietyHead', 'Active');
GO

INSERT INTO dbo.Students(StudentId, RegistrationNo, Department, Semester)
SELECT UserId, 'FA21-BCS-001', 'Computer Science', 8
FROM dbo.Users
WHERE Email='student@sms.local';
GO

INSERT INTO dbo.Societies(Name, Category, Description, HeadUserId, Status)
SELECT 'Developers Club', 'Technology', 'Workshops, hackathons, and software engineering practice.', UserId, 'Approved'
FROM dbo.Users WHERE Email='head@sms.local';

INSERT INTO dbo.Societies(Name, Category, Description, Status)
VALUES
('Gaming Society', 'Gaming', 'Campus tournaments, e-sports meetups, and game jams.', 'Approved'),
('Sports Society', 'Sports', 'Sports trials, tournaments, and fitness awareness drives.', 'Approved'),
('Literary Society', 'Literary', 'Debates, poetry, writing competitions, and reading circles.', 'Approved'),
('Media Society', 'Media', 'Photography, videography, coverage, and content production.', 'Approved');
GO

INSERT INTO dbo.Events(SocietyId, Title, Description, Venue, StartDateTime, EndDateTime, Capacity, Status, CreatedByUserId)
SELECT s.SocietyId, 'Intro to Git Workshop', 'Hands-on session for Git and GitHub basics.', 'Lab 3',
       DATEADD(DAY, 10, SYSUTCDATETIME()), DATEADD(HOUR, 2, DATEADD(DAY, 10, SYSUTCDATETIME())),
       40, 'Approved', u.UserId
FROM dbo.Societies s
CROSS JOIN dbo.Users u
WHERE s.Name='Developers Club' AND u.Email='head@sms.local';
GO
