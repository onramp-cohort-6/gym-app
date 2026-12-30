using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.Memberships.Contracts;
using Core.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

using Core.Application.Common.Paging;

/// <summary>M2 member subscriptions (contract "M2 Memberships and accounting"). Stubs.</summary>
[ApiController]
[Route("api/v1/subscriptions")]
[Authorize(Policy = PermissionCatalog.Policies.MembershipsManage)]
[GymModule(GymModuleTag.M2)]
public sealed class SubscriptionsStubsController : ControllerBase
{
    /// <summary>Subscriptions, offset page; filter by userId and status (Active, Frozen, Expired, Cancelled).</summary>
    [HttpGet]
    [Stub]
    [ProducesResponseType<BaseResponse<PagedResponse<SubscriptionDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PagedResponse<SubscriptionDto>>> GetSubscriptions(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] Guid? userId = null, [FromQuery] SubscriptionStatus? status = null) =>
        this.StubOk(StubPaging.Offset(
            MembershipSamples.Subscriptions.Where(s => (userId is null || s.Member.UserId == userId) && (status is null || s.Status == status)).ToList(),
            page, pageSize));

    /// <summary>Assign a plan to a member (user, plan, start date, discount); creates the due while gym.accounting is on, else due is null.</summary>
    [HttpPost]
    [Stub]
    [ProducesResponseType<BaseResponse<SubscriptionCreatedDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<SubscriptionCreatedDto>> Assign([FromBody] CreateSubscriptionRequest request)
    {
        var plan = MembershipSamples.Plans.FirstOrDefault(p => p.Id == request.PlanId) ?? MembershipSamples.Monthly;
        var member = GymSamples.Everyone.FirstOrDefault(m => m.UserId == request.UserId) ?? GymSamples.Rami;
        var discount = request.DiscountAmount ?? 0.00m;
        var subscription = new SubscriptionDto(Guid.Parse("6a1d0002-0002-4000-8000-0000000000ff"), member.Ref, plan.Id, plan.Name, request.StartsOn,
            request.StartsOn.AddDays(plan.DurationDays - 1), SubscriptionStatus.Active, plan.Price, discount, null, 0);
        var due = new DueDto(Guid.Parse("6a1d0002-0003-4000-8000-0000000000ff"), member.Ref, subscription.Id, plan.Price - discount, request.StartsOn, DueStatus.Open, null, null);
        return this.StubOk(new SubscriptionCreatedDto(subscription, due));
    }

    /// <summary>Freeze an active subscription.</summary>
    [HttpPost("{id:guid}/freeze")]
    [Stub]
    [StubErrors("Subscription.NotActive")]
    [ProducesResponseType<BaseResponse<SubscriptionDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<SubscriptionDto>> Freeze(Guid id) => this.StubOk(Find(id) with { Status = SubscriptionStatus.Frozen });

    /// <summary>Unfreeze; moves the end date by the frozen days.</summary>
    [HttpPost("{id:guid}/unfreeze")]
    [Stub]
    [ProducesResponseType<BaseResponse<SubscriptionDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<SubscriptionDto>> Unfreeze(Guid id)
    {
        var s = Find(id);
        return this.StubOk(s with { Status = SubscriptionStatus.Active, ExpiresOn = s.ExpiresOn.AddDays(s.FrozenDays) });
    }

    /// <summary>Cancel a subscription.</summary>
    [HttpPost("{id:guid}/cancel")]
    [Stub]
    [ProducesResponseType<BaseResponse<SubscriptionDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<SubscriptionDto>> Cancel(Guid id) => this.StubOk(Find(id) with { Status = SubscriptionStatus.Cancelled });

    /// <summary>Renew: a new subscription with RenewedFromId, starting the day after the old one ends; its due follows the same rule as assigning.</summary>
    [HttpPost("{id:guid}/renew")]
    [Stub]
    [ProducesResponseType<BaseResponse<SubscriptionCreatedDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<SubscriptionCreatedDto>> Renew(Guid id)
    {
        var old = Find(id);
        var plan = MembershipSamples.Plans.First(p => p.Id == old.PlanId);
        var starts = old.ExpiresOn.AddDays(1);
        var renewed = old with
        {
            Id = Guid.Parse("6a1d0002-0002-4000-8000-0000000000fe"), StartsOn = starts, ExpiresOn = starts.AddDays(plan.DurationDays - 1),
            Status = SubscriptionStatus.Active, PriceAtPurchase = plan.Price, DiscountAmount = 0.00m, RenewedFromId = old.Id, FrozenDays = 0,
        };
        var due = new DueDto(Guid.Parse("6a1d0002-0003-4000-8000-0000000000fe"), old.Member, renewed.Id, plan.Price, starts, DueStatus.Open, null, null);
        return this.StubOk(new SubscriptionCreatedDto(renewed, due));
    }

    private static SubscriptionDto Find(Guid id) =>
        MembershipSamples.Subscriptions.FirstOrDefault(s => s.Id == id) ?? MembershipSamples.OmarMonthly with { Id = id };
}
