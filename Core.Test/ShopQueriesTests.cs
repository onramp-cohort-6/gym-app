using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Controllers;
using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Features.Shop.Commands.SaveShopItem;
using Core.Application.Features.Shop.Contracts;
using Core.Application.Features.Shop.Queries.GetShopCategories;
using Core.Application.Features.Shop.Queries.GetShopItem;
using Core.Application.Features.Shop.Queries.GetShopItems;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Media;
using Core.Domain.Shop;
using Core.Infrastructure.Services;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>M6.3-B: browsing the shop. Categories and products are listed for any member of the gym, staff with <c>shop.manage</c> also see the switched-off ones, and nothing leaks across gyms.</summary>
[Collection("Integration")]
public sealed class ShopQueriesTests(PgContainerFixture pg) : IntegrationTestBase(pg)
{
    private async Task<Guid> SeedGymAsync()
    {
        var gym = new Workspace { Id = Guid.NewGuid(), Name = $"shop-{Uid()}", TimeZone = "Asia/Beirut", Kind = WorkspaceKind.Managed };
        await using var db = SeedDb();
        db.Workspaces.Add(gym);
        await db.SaveChangesAsync();
        return gym.Id;
    }

    private async Task<User> SeedUserAsync(Guid gymId, Guid roleId)
    {
        var id = Guid.NewGuid();
        var user = new User
        {
            Id = id, Email = $"u-{Uid()}@test.local", PasswordHash = "x", IsActive = true,
            Mfa = new MfaSettings { UserId = id }, Notifications = new NotificationSettings { UserId = id },
        };
        await using var db = SeedDb();
        db.Users.Add(user);
        db.WorkspaceMemberships.Add(new WorkspaceMembership { Id = Guid.NewGuid(), UserId = id, WorkspaceId = gymId, RoleId = roleId, IsActive = true });
        await db.SaveChangesAsync();
        return user;
    }

    private TestContext In(Guid gymId, User user) => As(user.Id, user.Email!, workspaceId: gymId);

    private async Task<ShopCategory> SeedCategoryAsync(Guid gymId, string name, int order, bool active = true)
    {
        var category = new ShopCategory { Id = Guid.NewGuid(), WorkspaceId = gymId, Name = name, SortOrder = order, IsActive = active };
        await using var db = SeedDb();
        db.ShopCategories.Add(category);
        await db.SaveChangesAsync();
        return category;
    }

    private async Task<ShopItem> SeedItemAsync(
        Guid gymId, Guid categoryId, string name, bool active = true, bool trackStock = false, int? stock = null, int? pointsPrice = null, Guid? mediaId = null)
    {
        var item = new ShopItem
        {
            Id = Guid.NewGuid(), WorkspaceId = gymId, CategoryId = categoryId, Name = name, Description = "Tasty", Price = 4m, PointsPrice = pointsPrice,
            TrackStock = trackStock, StockQuantity = stock, IsActive = active, MediaAssetId = mediaId,
        };
        await using var db = SeedDb();
        db.ShopItems.Add(item);
        await db.SaveChangesAsync();
        return item;
    }

    private async Task<Guid> SeedPhotoAsync(Guid gymId, Guid ownerId, MediaStatus status)
    {
        var id = Guid.NewGuid();
        await using var db = SeedDb();
        db.MediaAssets.Add(new MediaAsset
        {
            Id = id, WorkspaceId = gymId, OwnerUserId = ownerId, Kind = MediaKind.Image, Status = status, ObjectKey = $"media/{gymId}/{id}.webp",
            MimeType = "image/webp", SizeBytes = 1000, Width = 800, Height = 600, CreatedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return id;
    }

    /// <summary>A member sees the active categories in order with id and name only; a manager also gets the order, the flag and the switched-off ones; another gym's categories never show.</summary>
    [Fact]
    public async Task Categories_follow_the_caller_and_the_gym()
    {
        var gym = await SeedGymAsync();
        var other = await SeedGymAsync();
        var snacks = await SeedCategoryAsync(gym, "Snacks", 2);
        var shakes = await SeedCategoryAsync(gym, "Shakes", 1);
        var seasonal = await SeedCategoryAsync(gym, "Seasonal", 3, active: false);
        await SeedCategoryAsync(other, "Theirs", 1);
        var member = await SeedUserAsync(gym, GymRoles.MemberId);
        var manager = await SeedUserAsync(gym, GymRoles.ManagerId);

        await using var memberCtx = In(gym, member);
        var seenByMember = (await memberCtx.Sender.Send(new GetShopCategoriesQuery())).Value!.Items;
        await using var managerCtx = In(gym, manager);
        var seenByManager = (await managerCtx.Sender.Send(new GetShopCategoriesQuery())).Value!.Items;

        Assert.Equal([new ShopCategoryDto(shakes.Id, "Shakes", null, null), new ShopCategoryDto(snacks.Id, "Snacks", null, null)], seenByMember);
        Assert.Equal(
            [new ShopCategoryDto(shakes.Id, "Shakes", 1, true), new ShopCategoryDto(snacks.Id, "Snacks", 2, true), new ShopCategoryDto(seasonal.Id, "Seasonal", 3, false)],
            seenByManager);
    }

    /// <summary>The list can be cut to one category, flags a sold-out product instead of hiding it, hides switched-off products from members only and never shows another gym's products.</summary>
    [Fact]
    public async Task Items_filter_by_category_flag_stock_and_hide_inactive_for_members()
    {
        var gym = await SeedGymAsync();
        var other = await SeedGymAsync();
        var shakes = await SeedCategoryAsync(gym, "Shakes", 1);
        var snacks = await SeedCategoryAsync(gym, "Snacks", 2);
        var otherCategory = await SeedCategoryAsync(other, "Shakes", 1);
        var chocolate = await SeedItemAsync(gym, shakes.Id, "Chocolate shake", pointsPrice: 75);
        var bar = await SeedItemAsync(gym, snacks.Id, "Protein bar", trackStock: true, stock: 4);
        var soldOut = await SeedItemAsync(gym, snacks.Id, "Rice cakes", trackStock: true, stock: 0);
        var hidden = await SeedItemAsync(gym, snacks.Id, "Old bar", active: false);
        var seasonal = await SeedCategoryAsync(gym, "Seasonal", 3, active: false);
        var dates = await SeedItemAsync(gym, seasonal.Id, "Dates box");
        await SeedItemAsync(other, otherCategory.Id, "Their shake");
        var member = await SeedUserAsync(gym, GymRoles.MemberId);
        var manager = await SeedUserAsync(gym, GymRoles.ManagerId);

        await using var memberCtx = In(gym, member);
        var all = (await memberCtx.Sender.Send(new GetShopItemsQuery())).Value!;
        var snackRows = (await memberCtx.Sender.Send(new GetShopItemsQuery(snacks.Id))).Value!;
        var nobody = (await memberCtx.Sender.Send(new GetShopItemsQuery(otherCategory.Id))).Value!;
        await using var managerCtx = In(gym, manager);
        var staffSees = (await managerCtx.Sender.Send(new GetShopItemsQuery())).Value!;

        // A product in a switched-off category stays visible: only the product's own isActive hides it.
        Assert.Equal([chocolate.Id, bar.Id, soldOut.Id, dates.Id], all.Items.Select(i => i.Id));
        Assert.Equal(4, all.TotalCount);
        Assert.Equal((75, (int?)null), (all.Items[0].PointsPrice, all.Items[1].PointsPrice));
        Assert.Equal([true, true, false, true], all.Items.Select(i => i.IsInStock));
        Assert.Equal([bar.Id, soldOut.Id], snackRows.Items.Select(i => i.Id));
        Assert.Empty(nobody.Items);
        Assert.Equal(new[] { chocolate.Id, hidden.Id, bar.Id, soldOut.Id, dates.Id }.Order(), staffSees.Items.Select(i => i.Id).Order());
        Assert.False(staffSees.Items.Single(i => i.Id == hidden.Id).IsActive);
    }

    /// <summary>The list is paged: the page size is clamped, the total counts every match and a page past the end is empty.</summary>
    [Fact]
    public async Task Items_are_paged_with_a_total()
    {
        var gym = await SeedGymAsync();
        var category = await SeedCategoryAsync(gym, "Shakes", 1);
        foreach (var n in Enumerable.Range(1, 5))
            await SeedItemAsync(gym, category.Id, $"Shake {n}");
        var member = await SeedUserAsync(gym, GymRoles.MemberId);
        await using var ctx = In(gym, member);

        var first = (await ctx.Sender.Send(new GetShopItemsQuery(null, 1, 2))).Value!;
        var last = (await ctx.Sender.Send(new GetShopItemsQuery(null, 3, 2))).Value!;
        var beyond = (await ctx.Sender.Send(new GetShopItemsQuery(null, 4, 2))).Value!;
        var clamped = (await ctx.Sender.Send(new GetShopItemsQuery(null, 0, 1000))).Value!;

        Assert.Equal(["Shake 1", "Shake 2"], first.Items.Select(i => i.Name));
        Assert.Equal((5, 3), (first.TotalCount, first.TotalPages));
        Assert.Equal(["Shake 5"], last.Items.Select(i => i.Name));
        Assert.Empty(beyond.Items);
        Assert.Equal((1, 100), (clamped.Page, clamped.PageSize));
    }

    /// <summary>Two categories with the same sort order keep their products together: the list goes by category sort order, category name, then product name.</summary>
    [Fact]
    public async Task Items_stay_grouped_by_category_when_sort_orders_are_equal()
    {
        var gym = await SeedGymAsync();
        var snacks = await SeedCategoryAsync(gym, "Snacks", 0);
        var drinks = await SeedCategoryAsync(gym, "Drinks", 0);
        await SeedItemAsync(gym, snacks.Id, "Dates");
        await SeedItemAsync(gym, drinks.Id, "Cola");
        await SeedItemAsync(gym, snacks.Id, "Bar");
        await SeedItemAsync(gym, drinks.Id, "Apple juice");
        var member = await SeedUserAsync(gym, GymRoles.MemberId);
        await using var ctx = In(gym, member);

        var list = (await ctx.Sender.Send(new GetShopItemsQuery(null, 1, 50))).Value!;

        Assert.Equal(["Apple juice", "Cola", "Bar", "Dates"], list.Items.Select(i => i.Name));
    }

    /// <summary>One product: a member gets the reservation settings and the quantity left but not the stored staff fields; an inactive product, an unknown id and another gym's product are 404 for a member, while a manager still opens the inactive one.</summary>
    [Fact]
    public async Task Item_detail_respects_role_and_gym()
    {
        var gym = await SeedGymAsync();
        var other = await SeedGymAsync();
        var category = await SeedCategoryAsync(gym, "Supplements", 1);
        var otherCategory = await SeedCategoryAsync(other, "Supplements", 1);
        var manager = await SeedUserAsync(gym, GymRoles.ManagerId);
        var member = await SeedUserAsync(gym, GymRoles.MemberId);
        var photo = await SeedPhotoAsync(gym, manager.Id, MediaStatus.Ready);
        var creatine = await SeedItemAsync(gym, category.Id, "Creatine", trackStock: true, stock: 6, pointsPrice: 90, mediaId: photo);
        var old = await SeedItemAsync(gym, category.Id, "Old tub", active: false);
        var foreign = await SeedItemAsync(other, otherCategory.Id, "Theirs");

        await using var memberCtx = In(gym, member);
        var seen = (await memberCtx.Sender.Send(new GetShopItemQuery(creatine.Id))).Value!;
        await using var managerCtx = In(gym, manager);
        var staffSeen = (await managerCtx.Sender.Send(new GetShopItemQuery(creatine.Id))).Value!;

        Assert.Equal(("Tasty", 6, 90, 3, 48, (Guid?)null, (int?)null), (seen.Description, seen.AvailableQuantity, seen.PointsPrice, seen.MaxPerReservation, seen.ReservationValidHours, seen.MediaAssetId, seen.StockQuantity));
        Assert.Equal((photo, 6), (staffSeen.MediaAssetId, staffSeen.StockQuantity));
        foreach (var id in new[] { old.Id, foreign.Id, Guid.NewGuid() })
            Assert.Equal("Shop.ItemNotFound", (await memberCtx.Sender.Send(new GetShopItemQuery(id))).Error.Code);
        Assert.Equal("Shop.ItemNotFound", (await managerCtx.Sender.Send(new GetShopItemQuery(foreign.Id))).Error.Code);
        Assert.True((await managerCtx.Sender.Send(new GetShopItemQuery(old.Id))).IsSuccess);
    }

    /// <summary>A photo that is still being processed can be saved on a product (staff upload and save straight away), but no address is shown until it is ready, in the list, the detail and the save answer.</summary>
    [Fact]
    public async Task A_processing_photo_is_accepted_but_has_no_address_yet()
    {
        var gym = await SeedGymAsync();
        var manager = await SeedUserAsync(gym, GymRoles.ManagerId);
        var category = await SeedCategoryAsync(gym, "Shakes", 1);
        var processing = await SeedPhotoAsync(gym, manager.Id, MediaStatus.Processing);
        await using var ctx = In(gym, manager);

        var saved = await ctx.Sender.Send(new SaveShopItemCommand(
            null, new SaveShopItemRequest(category.Id, "Shake", null, processing, 4m, null, false, null, 3, 48, true, true)));
        var detail = await ctx.Sender.Send(new GetShopItemQuery(saved.Value!.Id));
        var list = await ctx.Sender.Send(new GetShopItemsQuery());

        Assert.True(saved.IsSuccess);
        Assert.Equal(processing, saved.Value.MediaAssetId);
        Assert.Null(saved.Value.PhotoUrl);
        Assert.Null(detail.Value!.PhotoUrl);
        Assert.Null(Assert.Single(list.Value!.Items).PhotoUrl);
    }

    /// <summary>Only a ready photo gets an address (public base address plus object key); an uploaded or processing one gets none, and nothing is built while the integration is not set up.</summary>
    [Fact]
    public async Task Only_ready_photos_get_an_address()
    {
        var ready = new MediaAsset { Id = Guid.NewGuid(), Status = MediaStatus.Ready, ObjectKey = "media/gym/a.webp" };
        var processing = new MediaAsset { Id = Guid.NewGuid(), Status = MediaStatus.Processing, ObjectKey = "media/gym/b.webp" };
        var uploaded = new MediaAsset { Id = Guid.NewGuid(), Status = MediaStatus.Uploaded, ObjectKey = "media/gym/c.webp" };

        var configured = new MediaUrlResolver(new FakeSettings("""{"publicBaseUrl":"https://cdn.example.com/"}"""));
        var missing = new MediaUrlResolver(new FakeSettings(null));

        var urls = await configured.GetReadyUrlsAsync([ready, ready, processing, uploaded]);
        Assert.Equal(new KeyValuePair<Guid, string>(ready.Id, "https://cdn.example.com/media/gym/a.webp"), Assert.Single(urls));
        Assert.Empty(await missing.GetReadyUrlsAsync([ready]));
        Assert.Empty(await configured.GetReadyUrlsAsync([]));
    }

    /// <summary>With gym.shop off all three reads answer Feature.Disabled.</summary>
    [Fact]
    public async Task Feature_off_refuses_every_read()
    {
        var gym = await SeedGymAsync();
        var member = await SeedUserAsync(gym, GymRoles.MemberId);
        await SetPlatformFeatureAsync(FeatureRegistry.Keys.GymShop, false);
        try
        {
            await using var ctx = In(gym, member);
            var codes = new[]
            {
                (await ctx.Sender.Send(new GetShopCategoriesQuery())).Error.Code,
                (await ctx.Sender.Send(new GetShopItemsQuery())).Error.Code,
                (await ctx.Sender.Send(new GetShopItemQuery(Guid.NewGuid()))).Error.Code,
            };

            Assert.All(codes, code => Assert.Equal("Feature.Disabled", code));
        }
        finally
        {
            await ResetFeatureSwitchesAsync();
        }
    }

    /// <summary>The reads are open to any signed-in member, the writes need shop.manage on the action.</summary>
    [Fact]
    public void Reads_are_for_members_and_writes_need_shop_manage()
    {
        foreach (var controller in new[] { typeof(ShopCategoriesController), typeof(ShopItemsController) })
        {
            Assert.Null(controller.GetCustomAttribute<AuthorizeAttribute>()!.Policy);
            foreach (var action in controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                var policy = action.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
                var isWrite = action.GetCustomAttribute<HttpPostAttribute>() is not null || action.GetCustomAttribute<HttpPutAttribute>() is not null;
                Assert.Equal(isWrite ? PermissionCatalog.Policies.ShopManage : null, policy);
            }
        }
    }

    private sealed class FakeSettings(string? json) : IAppIntegrationSettingsProvider
    {
        public Task<AppIntegrationCredential?> GetAsync(string code, CancellationToken cancellationToken = default) =>
            Task.FromResult<AppIntegrationCredential?>(json is null ? null : new AppIntegrationCredential("s", true, json));
    }
}
