CREATE TABLE dbo.Batches (
    Id int NOT NULL IDENTITY,
    Name nvarchar(300) NOT NULL,
    CreatedAt datetimeoffset NOT NULL,
    UpdatedAt datetimeoffset NOT NULL,
    CONSTRAINT PK_Batches PRIMARY KEY (Id)
);

CREATE TABLE dbo.BatchCards (
    Id int NOT NULL IDENTITY,
    BatchId int NOT NULL,
    Position int NOT NULL,
    Sku nvarchar(100) NULL,
    Title nvarchar(300) NULL,
    Game nvarchar(100) NULL,
    CardName nvarchar(300) NULL,
    SetName nvarchar(300) NULL,
    CardNumber nvarchar(100) NULL,
    Rarity nvarchar(100) NULL,
    Language nvarchar(100) NULL,
    CardCondition nvarchar(100) NULL,
    -- Four decimal places so a mistyped price like 0.805 reaches validation instead of being rounded away.
    Price decimal(18,4) NULL,
    Quantity int NOT NULL,
    StoreCategory nvarchar(300) NULL,
    CategoryId nvarchar(100) NULL,
    Description nvarchar(max) NULL,
    ImagePaths nvarchar(max) NULL,
    ListingId nvarchar(100) NULL,
    OfferId nvarchar(100) NULL,
    ListedAt datetimeoffset NULL,
    UpdatedAt datetimeoffset NOT NULL,
    CONSTRAINT PK_BatchCards PRIMARY KEY (Id),
    CONSTRAINT FK_BatchCards_Batches_BatchId FOREIGN KEY (BatchId) REFERENCES dbo.Batches (Id) ON DELETE CASCADE
);

CREATE TABLE dbo.ListingRuns (
    Id int NOT NULL IDENTITY,
    BatchId int NOT NULL,
    Environment nvarchar(20) NOT NULL,
    IsDryRun bit NOT NULL,
    StartedAt datetimeoffset NOT NULL,
    FinishedAt datetimeoffset NULL,
    CONSTRAINT PK_ListingRuns PRIMARY KEY (Id),
    CONSTRAINT FK_ListingRuns_Batches_BatchId FOREIGN KEY (BatchId) REFERENCES dbo.Batches (Id) ON DELETE CASCADE
);

CREATE TABLE dbo.ListingRunItems (
    Id int NOT NULL IDENTITY,
    ListingRunId int NOT NULL,
    BatchCardId int NULL,
    Sku nvarchar(100) NULL,
    Title nvarchar(300) NULL,
    Status nvarchar(20) NOT NULL,
    ListingId nvarchar(100) NULL,
    OfferId nvarchar(100) NULL,
    Errors nvarchar(max) NULL,
    Warnings nvarchar(max) NULL,
    CONSTRAINT PK_ListingRunItems PRIMARY KEY (Id),
    CONSTRAINT FK_ListingRunItems_ListingRuns_ListingRunId FOREIGN KEY (ListingRunId) REFERENCES dbo.ListingRuns (Id) ON DELETE CASCADE
);
GO

CREATE INDEX IX_BatchCards_BatchId_Position ON dbo.BatchCards (BatchId, Position);
CREATE INDEX IX_ListingRunItems_ListingRunId ON dbo.ListingRunItems (ListingRunId);
CREATE INDEX IX_ListingRuns_BatchId ON dbo.ListingRuns (BatchId);
