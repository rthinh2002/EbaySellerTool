-- The latest eBay price suggestion for each card, and what the seller did with it.
-- Query is the search it was made for (game, name and number); when those change, the suggestion is out of date
-- and a new one is fetched.
CREATE TABLE dbo.CardPriceSuggestions (
    BatchCardId int NOT NULL,
    Query nvarchar(100) NOT NULL,
    Status nvarchar(20) NOT NULL,
    SuggestedPrice decimal(18,2) NULL,
    ListingCount int NOT NULL,
    LowestTotal decimal(18,2) NULL,
    HighestTotal decimal(18,2) NULL,
    SearchUrl nvarchar(1000) NULL,
    Error nvarchar(max) NULL,
    UpdatedAt datetimeoffset NOT NULL,
    CONSTRAINT PK_CardPriceSuggestions PRIMARY KEY (BatchCardId),
    CONSTRAINT FK_CardPriceSuggestions_BatchCards_BatchCardId FOREIGN KEY (BatchCardId) REFERENCES dbo.BatchCards (Id) ON DELETE CASCADE
);
