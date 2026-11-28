-- =========================================================================
-- User Monitoring & Activity Tracking System - Database Migration Script
-- =========================================================================

IF OBJECT_ID('dbo.UserLoginHistory', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.UserLoginHistory (
        LoginHistoryID      BIGINT IDENTITY(1,1) PRIMARY KEY,
        UserID              INT NOT NULL,
        UserName            NVARCHAR(50) NOT NULL,
        SessionToken        UNIQUEIDENTIFIER NOT NULL,
        LoginTime           DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
        LogoutTime          DATETIME2 NULL,
        LastActivityTime    DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
        StayDurationSeconds INT NOT NULL DEFAULT 0,
        IsOnline            BIT NOT NULL DEFAULT 1,
        LogoutReason        NVARCHAR(50) NULL,
        IpAddress           NVARCHAR(50) NULL,
        Browser             NVARCHAR(100) NULL,
        Device              NVARCHAR(100) NULL,
        UserAgent           NVARCHAR(500) NULL
    );

    CREATE INDEX IX_UserLoginHistory_UserID_LoginTime ON dbo.UserLoginHistory(UserID, LoginTime DESC);
    CREATE INDEX IX_UserLoginHistory_IsOnline_LastActivity ON dbo.UserLoginHistory(IsOnline, LastActivityTime);
    CREATE UNIQUE INDEX IX_UserLoginHistory_SessionToken ON dbo.UserLoginHistory(SessionToken);
END
GO

IF OBJECT_ID('dbo.UserActivityLog', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.UserActivityLog (
        ActivityLogID   BIGINT IDENTITY(1,1) PRIMARY KEY,
        UserID          INT NOT NULL,
        UserName        NVARCHAR(50) NOT NULL,
        ActionType      NVARCHAR(20) NOT NULL,
        ModuleName      NVARCHAR(100) NOT NULL,
        RecordId        NVARCHAR(100) NULL,
        Description     NVARCHAR(500) NOT NULL,
        OldValues       NVARCHAR(MAX) NULL,
        NewValues       NVARCHAR(MAX) NULL,
        IpAddress       NVARCHAR(50) NULL,
        ActionDateTime  DATETIME2 NOT NULL DEFAULT SYSDATETIME()
    );

    CREATE INDEX IX_UserActivityLog_ActionDateTime ON dbo.UserActivityLog(ActionDateTime DESC);
    CREATE INDEX IX_UserActivityLog_UserID_Module ON dbo.UserActivityLog(UserID, ModuleName);
END
GO
