-- Runs now execute in the background, so each one records where it is and why it failed.
-- Runs saved before this script had already finished, hence the default.
ALTER TABLE dbo.ListingRuns ADD
    Status nvarchar(20) NOT NULL CONSTRAINT DF_ListingRuns_Status DEFAULT 'Finished',
    Error nvarchar(max) NULL,
    DryRunPlan nvarchar(max) NULL;
GO

CREATE INDEX IX_ListingRuns_Status ON dbo.ListingRuns (Status);
