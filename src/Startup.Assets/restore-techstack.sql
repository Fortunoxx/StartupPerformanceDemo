SET NOCOUNT ON;

DECLARE @BackupPath nvarchar(260) = N'/tmp/TechStackDatabase.bak';
DECLARE @DataPath nvarchar(260) = N'/var/opt/mssql/data/TechStackDatabase.mdf';
DECLARE @LogPath nvarchar(260) = N'/var/opt/mssql/data/TechStackDatabase_log.ldf';

DECLARE @files TABLE
(
    LogicalName nvarchar(128),
    PhysicalName nvarchar(260),
    [Type] char(1),
    FileGroupName nvarchar(128),
    [Size] numeric(20, 0),
    MaxSize numeric(20, 0),
    FileId int,
    CreateLSN numeric(25, 0),
    DropLSN numeric(25, 0),
    UniqueId uniqueidentifier,
    ReadOnlyLSN numeric(25, 0),
    ReadWriteLSN numeric(25, 0),
    BackupSizeInBytes bigint,
    SourceBlockSize int,
    FileGroupId int,
    LogGroupGUID uniqueidentifier,
    DifferentialBaseLSN numeric(25, 0),
    DifferentialBaseGUID uniqueidentifier,
    IsReadOnly bit,
    IsPresent bit,
    TDEThumbprint varbinary(32),
    SnapshotURL nvarchar(360)
);

INSERT INTO @files
EXEC ('RESTORE FILELISTONLY FROM DISK = ''' + @BackupPath + '''');

DECLARE @DataLogicalName nvarchar(128) =
(
    SELECT TOP (1) LogicalName
    FROM @files
    WHERE [Type] = 'D'
    ORDER BY FileId
);

DECLARE @LogLogicalName nvarchar(128) =
(
    SELECT TOP (1) LogicalName
    FROM @files
    WHERE [Type] = 'L'
    ORDER BY FileId
);

IF DB_ID(N'TechStackDatabase') IS NOT NULL
BEGIN
    ALTER DATABASE [TechStackDatabase] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
END

DECLARE @restoreSql nvarchar(max) = N'
RESTORE DATABASE [TechStackDatabase]
FROM DISK = ''' + @BackupPath + '''
WITH REPLACE,
MOVE ''' + @DataLogicalName + ''' TO ''' + @DataPath + ''',
MOVE ''' + @LogLogicalName + ''' TO ''' + @LogPath + ''',
RECOVERY,
STATS = 5;';

EXEC (@restoreSql);

ALTER DATABASE [TechStackDatabase] SET MULTI_USER;
GO
