-- The eBay search link is now built from Query whenever it is shown, so it always matches the card's own search
-- (game, name and number). The stored copy used the wider game + name search and is no longer read.
ALTER TABLE dbo.CardPriceSuggestions DROP COLUMN SearchUrl;
