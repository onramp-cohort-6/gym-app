using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Core.Api.Controllers;
using Core.Application.Common.Interfaces;
using Core.Application.Features.Shop.Commands.CreateShopCategory;
using Core.Application.Features.Shop.Commands.SaveShopItem;
using Core.Application.Features.Shop.Commands.UpdateShopCategory;
using Core.Application.Features.Shop.Contracts;
using Core.Domain.Identity;
using Core.Domain.Media;
using Core.Infrastructure.Services;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>M6.1-B: shop categories and products written by staff (<c>shop.manage</c>): unique names, the category and photo checks, stock rules and the gym filter.</summary>
[Collection("Integration")]
public sealed class ShopManagementTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private async Task<(Workspace Gym, User Staff)> SeedAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"sh-{Uid()}", TimeZone = "Asia/Beirut" };
        var id = Guid.NewGuid();
        var staff = new User
        {
            Id = id, Email = $"sh-{Uid()}@test.local", PasswordHash = "x", IsActive = true,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        db.Users.Add(staff);
        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            Id = Guid.NewGuid(), UserId = id, WorkspaceId = gym.Id, RoleId = AdminRoleId, IsActive = true, JoinedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return (gym, staff);
    }

    private static SaveShopItemRequest Item(Guid categoryId, Guid? mediaId = null, bool trackStock = false, int? stock = null) =>
        new(categoryId, "Protein shake", "Vanilla", mediaId, 4.5m, 150, trackStock, stock, 3, 48, true, true);

    private async Task<Guid> SeedImageAsync(Workspace gym, User owner, MediaStatus status = MediaStatus.Uploaded, MediaKind kind = MediaKind.Image)
    {
        var id = Guid.NewGuid();
        await using var db = SeedDb();
        db.MediaAssets.Add(new MediaAsset
        {
            Id = id, WorkspaceId = gym.Id, OwnerUserId = owner.Id, Kind = kind, Status = status, ObjectKey = $"media/{gym.Id}/{id}.webp",
            MimeType = "image/webp", SizeBytes = 1000, Width = 800, Height = 600, CreatedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return id;
    }

    /// <summary>A category is created, its name is unique in the gym ignoring case (another gym may reuse it), and it can be renamed and switched off.</summary>
    [Fact]
    public async Task Category_names_are_unique_per_gym_and_can_be_edited()
    {
        var (gym, staff) = await SeedAsync();
        var (otherGym, otherStaff) = await SeedAsync();
        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym.Id);
        await using var otherCtx = As(otherStaff.Id, otherStaff.Email!, workspaceId: otherGym.Id);

        var shakes = await ctx.Sender.Send(new CreateShopCategoryCommand("Shakes", 1));
        var duplicate = await ctx.Sender.Send(new CreateShopCategoryCommand("  shakes ", 2));
        var elsewhere = await otherCtx.Sender.Send(new CreateShopCategoryCommand("Shakes", 1));
        var snacks = await ctx.Sender.Send(new CreateShopCategoryCommand("Snacks", 2));
        var clash = await ctx.Sender.Send(new UpdateShopCategoryCommand(snacks.Value!.Id, "SHAKES", 2, true));
        var edit = await ctx.Sender.Send(new UpdateShopCategoryCommand(snacks.Value.Id, "Bars", 5, false));

        Assert.Equal(("Shakes", 1, true), (shakes.Value!.Name, shakes.Value.SortOrder, shakes.Value.IsActive));
        Assert.Equal("Shop.CategoryNameTaken", duplicate.Error.Code);
        Assert.True(elsewhere.IsSuccess);
        Assert.Equal("Shop.CategoryNameTaken", clash.Error.Code);
        Assert.Equal(("Bars", 5, false), (edit.Value!.Name, edit.Value.SortOrder, edit.Value.IsActive));
    }

    /// <summary>A category of another gym is 404, and an empty name or negative order is a validation error.</summary>
    [Fact]
    public async Task Category_update_needs_a_category_of_this_gym_and_valid_fields()
    {
        var (gym, staff) = await SeedAsync();
        var (otherGym, otherStaff) = await SeedAsync();
        await using var otherCtx = As(otherStaff.Id, otherStaff.Email!, workspaceId: otherGym.Id);
        var foreign = (await otherCtx.Sender.Send(new CreateShopCategoryCommand("Mine", 1))).Value!;

        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym.Id);
        Assert.Equal("Shop.CategoryNotFound", (await ctx.Sender.Send(new UpdateShopCategoryCommand(foreign.Id, "Stolen", 1, true))).Error.Code);
        Assert.Equal("Validation.Failed", (await ctx.Sender.Send(new CreateShopCategoryCommand(" ", 1))).Error.Code);
        Assert.Equal("Validation.Failed", (await ctx.Sender.Send(new CreateShopCategoryCommand("Ok", -1))).Error.Code);
    }

    /// <summary>A product is created with the documented defaults visible, stock tracking drives in-stock, and an update replaces every field.</summary>
    [Fact]
    public async Task Item_is_created_and_updated()
    {
        var (gym, staff) = await SeedAsync();
        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym.Id);
        var category = (await ctx.Sender.Send(new CreateShopCategoryCommand("Shakes", 1))).Value!;

        var created = await ctx.Sender.Send(new SaveShopItemCommand(null, Item(category.Id, trackStock: true, stock: 5)));
        var item = created.Value!;
        Assert.Equal((true, 5, 150, 3, 48, true), (item.IsInStock, item.AvailableQuantity, item.PointsPrice, item.MaxPerReservation, item.ReservationValidHours, item.MemberMayCancel));

        var soldOut = await ctx.Sender.Send(new SaveShopItemCommand(item.Id, Item(category.Id, trackStock: true, stock: 0) with { Name = "Mass gainer", IsActive = false }));
        Assert.Equal(("Mass gainer", false, false, 0), (soldOut.Value!.Name, soldOut.Value.IsActive, soldOut.Value.IsInStock, soldOut.Value.AvailableQuantity));

        var untracked = await ctx.Sender.Send(new SaveShopItemCommand(item.Id, Item(category.Id, trackStock: false, stock: 9)));
        Assert.Equal((true, (int?)null, (int?)null), (untracked.Value!.IsInStock, untracked.Value.AvailableQuantity, untracked.Value.StockQuantity));
    }

    /// <summary>Unknown product, another gym's category, and a photo that is missing, pending, not an image or from another gym are all 404.</summary>
    [Fact]
    public async Task Item_references_must_exist_in_this_gym()
    {
        var (gym, staff) = await SeedAsync();
        var (otherGym, otherStaff) = await SeedAsync();
        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym.Id);
        await using var otherCtx = As(otherStaff.Id, otherStaff.Email!, workspaceId: otherGym.Id);
        var category = (await ctx.Sender.Send(new CreateShopCategoryCommand("Shakes", 1))).Value!;
        var foreignCategory = (await otherCtx.Sender.Send(new CreateShopCategoryCommand("Theirs", 1))).Value!;
        var foreignImage = await SeedImageAsync(otherGym, otherStaff);

        Assert.Equal("Shop.ItemNotFound", (await ctx.Sender.Send(new SaveShopItemCommand(Guid.NewGuid(), Item(category.Id)))).Error.Code);
        Assert.Equal("Shop.CategoryNotFound", (await ctx.Sender.Send(new SaveShopItemCommand(null, Item(foreignCategory.Id)))).Error.Code);
        foreach (var mediaId in new[]
                 {
                     Guid.NewGuid(), foreignImage, await SeedImageAsync(gym, staff, MediaStatus.Pending),
                     await SeedImageAsync(gym, staff, MediaStatus.Failed), await SeedImageAsync(gym, staff, MediaStatus.Uploaded, MediaKind.Video),
                 })
            Assert.Equal("Media.NotFound", (await ctx.Sender.Send(new SaveShopItemCommand(null, Item(category.Id, mediaId)))).Error.Code);

        var ok = await ctx.Sender.Send(new SaveShopItemCommand(null, Item(category.Id, await SeedImageAsync(gym, staff))));
        Assert.True(ok.IsSuccess);
        Assert.NotNull(ok.Value!.MediaAssetId);
    }

    /// <summary>Bad numbers are 422: negative price, a points price of 0, no stock count while tracking, and a limit below 1.</summary>
    [Fact]
    public async Task Item_numbers_are_validated()
    {
        var (gym, staff) = await SeedAsync();
        await using var ctx = As(staff.Id, staff.Email!, workspaceId: gym.Id);
        var category = (await ctx.Sender.Send(new CreateShopCategoryCommand("Shakes", 1))).Value!;

        foreach (var bad in new[]
                 {
                     Item(category.Id) with { Price = -1m }, Item(category.Id) with { PointsPrice = 0 },
                     Item(category.Id, trackStock: true, stock: null), Item(category.Id) with { MaxPerReservation = 0 },
                     Item(category.Id) with { ReservationValidHours = 0 }, Item(category.Id) with { Name = "" },
                 })
            Assert.Equal("Validation.Failed", (await ctx.Sender.Send(new SaveShopItemCommand(null, bad))).Error.Code);
    }

    /// <summary>The photo address is the Cloudflare public base address plus the object key, and absent when the integration is not set up.</summary>
    [Fact]
    public async Task Photo_url_is_built_from_the_public_base_address()
    {
        var asset = new MediaAsset { ObjectKey = "media/gym/abc.webp" };

        var configured = new MediaUrlResolver(new FakeSettings("""{"accountId":"a","publicBaseUrl":"https://cdn.example.com/"}"""));
        var missing = new MediaUrlResolver(new FakeSettings(null));
        var blank = new MediaUrlResolver(new FakeSettings("""{"accountId":"a"}"""));

        Assert.Equal("https://cdn.example.com/media/gym/abc.webp", await configured.GetUrlAsync(asset));
        Assert.Null(await missing.GetUrlAsync(asset));
        Assert.Null(await blank.GetUrlAsync(asset));
    }

    /// <summary>Both write routes need the shop management permission.</summary>
    [Fact]
    public void Write_routes_need_shop_manage()
    {
        foreach (var controller in new[] { typeof(ShopCategoriesController), typeof(ShopItemsController) })
            Assert.Equal(PermissionCatalog.Policies.ShopManage, controller.GetCustomAttribute<AuthorizeAttribute>()?.Policy);
    }

    private sealed class FakeSettings(string? json) : IAppIntegrationSettingsProvider
    {
        public Task<AppIntegrationCredential?> GetAsync(string code, CancellationToken cancellationToken = default) =>
            Task.FromResult<AppIntegrationCredential?>(json is null ? null : new AppIntegrationCredential("s", true, json));
    }
}
