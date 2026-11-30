using Microsoft.EntityFrameworkCore;

namespace EbaySellerTool.Api.Data;

public sealed class SellerToolDbContext(DbContextOptions<SellerToolDbContext> options) : DbContext(options)
{
    private const int ShortText = 100;
    private const int MediumText = 300;

    public DbSet<Batch> Batches => Set<Batch>();
    public DbSet<BatchCard> BatchCards => Set<BatchCard>();
    public DbSet<ListingRun> ListingRuns => Set<ListingRun>();
    public DbSet<ListingRunItem> ListingRunItems => Set<ListingRunItem>();
    public DbSet<AppSetting> AppSettings => Set<AppSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Batch>(batch =>
        {
            batch.Property(b => b.Name).HasMaxLength(MediumText);
            batch.HasMany(b => b.Cards).WithOne(c => c.Batch).HasForeignKey(c => c.BatchId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BatchCard>(card =>
        {
            card.HasIndex(c => new { c.BatchId, c.Position });
            card.Property(c => c.Sku).HasMaxLength(ShortText);
            card.Property(c => c.Title).HasMaxLength(MediumText);
            card.Property(c => c.Game).HasMaxLength(ShortText);
            card.Property(c => c.CardName).HasMaxLength(MediumText);
            card.Property(c => c.SetName).HasMaxLength(MediumText);
            card.Property(c => c.CardNumber).HasMaxLength(ShortText);
            card.Property(c => c.Rarity).HasMaxLength(ShortText);
            card.Property(c => c.Language).HasMaxLength(ShortText);
            card.Property(c => c.CardCondition).HasMaxLength(ShortText);
            // Four decimal places so a mistyped price like 0.805 reaches validation instead of being rounded away.
            card.Property(c => c.Price).HasPrecision(18, 4);
            card.Property(c => c.StoreCategory).HasMaxLength(MediumText);
            card.Property(c => c.CategoryId).HasMaxLength(ShortText);
            card.Property(c => c.ListingId).HasMaxLength(ShortText);
            card.Property(c => c.OfferId).HasMaxLength(ShortText);
            card.Ignore(c => c.PriceSuggestionQuery);
            card.Ignore(c => c.CurrentPriceSuggestion);
            card.HasOne(c => c.PriceSuggestion).WithOne().HasForeignKey<CardPriceSuggestion>(s => s.BatchCardId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ListingRun>(run =>
        {
            run.Property(r => r.Environment).HasConversion<string>().HasMaxLength(20);
            run.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
            run.Ignore(r => r.IsActive);
            run.HasOne(r => r.Batch).WithMany().HasForeignKey(r => r.BatchId).OnDelete(DeleteBehavior.Cascade);
            run.HasMany(r => r.Items).WithOne().HasForeignKey(i => i.ListingRunId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CardPriceSuggestion>(suggestion =>
        {
            suggestion.ToTable("CardPriceSuggestions");
            suggestion.HasKey(s => s.BatchCardId);
            suggestion.Property(s => s.Query).HasMaxLength(ShortText);
            suggestion.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);
            suggestion.Property(s => s.SuggestedPrice).HasPrecision(18, 2);
            suggestion.Property(s => s.LowestTotal).HasPrecision(18, 2);
            suggestion.Property(s => s.HighestTotal).HasPrecision(18, 2);
            suggestion.Property(s => s.SearchUrl).HasMaxLength(1000);
        });

        modelBuilder.Entity<AppSetting>(setting =>
        {
            setting.HasKey(s => new { s.Scope, s.Name });
            setting.Property(s => s.Scope).HasMaxLength(20);
            setting.Property(s => s.Name).HasMaxLength(200);
        });

        modelBuilder.Entity<ListingRunItem>(item =>
        {
            item.Property(i => i.Status).HasConversion<string>().HasMaxLength(20);
            item.Property(i => i.Sku).HasMaxLength(ShortText);
            item.Property(i => i.Title).HasMaxLength(MediumText);
            item.Property(i => i.ListingId).HasMaxLength(ShortText);
            item.Property(i => i.OfferId).HasMaxLength(ShortText);
        });
    }
}
