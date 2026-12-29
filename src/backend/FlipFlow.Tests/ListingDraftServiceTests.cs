using FlipFlow.Application.Contracts.Content;
using FlipFlow.Application.Validators.Content;
using FlipFlow.Domain.Entities;
using FlipFlow.Infrastructure.Data;
using FlipFlow.Infrastructure.Services;

namespace FlipFlow.Tests;

public sealed class ListingDraftServiceTests(SqliteDbFixture db) : IClassFixture<SqliteDbFixture>
{
    [Fact]
    public async Task Generate_edit_and_apply_persists_the_draft_and_preserves_asking_price()
    {
        var item = new Item
        {
            Title = "Desk lamp",
            Brand = "IKEA",
            AskingPrice = 42.95m,
            PurchaseCost = 10.25m,
            AiEstimateLow = 35m,
            AiEstimateHigh = 50m
        };

        Guid draftId;
        await using (var context = db.CreateContext())
        {
            context.Items.Add(item);
            await context.SaveChangesAsync();
            var generated = await CreateService(context).GenerateAsync(item.Id);

            Assert.Equal("Desk lamp", generated.Title);
            Assert.Equal("IKEA", generated.Brand);
            Assert.False(generated.IsAiGenerated);
            draftId = generated.Id;
        }

        await using (var context = db.CreateContext())
        {
            var drafts = CreateService(context);
            Assert.Equal(draftId, (await drafts.GetAsync(item.Id)).Id);
            await drafts.UpdateAsync(item.Id, new DraftContent
            {
                Title = "Adjustable desk lamp",
                Description = "Tested and working.",
                Brand = "IKEA",
                Model = "X1",
                Category = "Lighting",
                ConditionNotes = "Small mark on the base.",
                MissingInfo = ["Year"]
            });
        }

        await using (var context = db.CreateContext())
        {
            var drafts = CreateService(context);
            var edited = await drafts.GetAsync(item.Id);
            Assert.Equal(draftId, edited.Id);
            Assert.Equal("Year", Assert.Single(edited.MissingInfo));
            Assert.Equal("Desk lamp", (await context.Items.FindAsync(item.Id))!.Title);
            await drafts.ApplyAsync(item.Id);
        }

        await using var verification = db.CreateContext();
        var applied = (await verification.Items.FindAsync(item.Id))!;
        Assert.Equal("Adjustable desk lamp", applied.Title);
        Assert.Equal("Tested and working.", applied.Description);
        Assert.Equal("IKEA", applied.Brand);
        Assert.Equal("X1", applied.Model);
        Assert.Equal("Lighting", applied.Category);
        Assert.Equal("Small mark on the base.", applied.ConditionNotes);
        Assert.Equal(42.95m, applied.AskingPrice);
        Assert.Equal(10.25m, applied.PurchaseCost);
        Assert.Equal(35m, applied.AiEstimateLow);
        Assert.Equal(50m, applied.AiEstimateHigh);
    }

    private static ListingDraftService CreateService(AppDbContext context) =>
        new(context, new TemplateListingContentGenerator(), new DraftContentValidator(), new SystemClock());
}
