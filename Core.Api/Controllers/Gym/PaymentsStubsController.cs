using Core.Api.Common.Responses;
using Core.Api.Idempotency;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.Memberships.Contracts;
using Core.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

using Core.Application.Common.Paging;

/// <summary>M2 staff-recorded payments and receipts (contract "M2 Memberships and accounting"). Stubs.</summary>
[ApiController]
[Route("api/v1/payments")]
[Authorize]
[GymModule(GymModuleTag.M2)]
public sealed class PaymentsStubsController : ControllerBase
{
    /// <summary>Record a payment (amount, method, kind, due ids); closes the dues it pays and returns the receipt number. Idempotency-Key header.</summary>
    [HttpPost]
    [Stub]
    [Idempotent]
    [Authorize(Policy = PermissionCatalog.Policies.PaymentsRecord)]
    [ProducesResponseType<BaseResponse<PaymentDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PaymentDto>> Record(
        [FromBody] RecordPaymentRequest request, [FromHeader(Name = "Idempotency-Key")] Guid? idempotencyKey)
    {
        var member = GymSamples.Everyone.FirstOrDefault(m => m.UserId == request.UserId) ?? GymSamples.Omar;
        return this.StubOk(new PaymentDto(Guid.Parse("6a1d0002-0004-4000-8000-0000000000ff"), member.Ref, request.Amount, request.Method, request.Kind,
            GymSamples.Now, "R-2026-0234", GymSamples.Maya.DisplayName, request.Note, request.DueIds));
    }

    /// <summary>Payments, offset page, newest first; filter by userId and a gym-local date range.</summary>
    [HttpGet]
    [Stub]
    [Authorize(Policy = PermissionCatalog.Policies.PaymentsRecord)]
    [ProducesResponseType<BaseResponse<PagedResponse<PaymentDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PagedResponse<PaymentDto>>> GetPayments(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] Guid? userId = null,
        [FromQuery] DateOnly? from = null, [FromQuery] DateOnly? to = null) =>
        this.StubOk(StubPaging.Offset(
            MembershipSamples.Payments.Where(p => (userId is null || p.Member.UserId == userId)
                && (from is null || DateOnly.FromDateTime(p.PaidAt.UtcDateTime) >= from)
                && (to is null || DateOnly.FromDateTime(p.PaidAt.UtcDateTime) <= to)).ToList(),
            page, pageSize));

    /// <summary>Printable receipt data, numbered per gym. payments.record or the paying member (checked by the handler).</summary>
    [HttpGet("{id:guid}/receipt")]
    [Stub]
    [ProducesResponseType<BaseResponse<ReceiptDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ReceiptDto>> GetReceipt(Guid id) =>
        this.StubOk(MembershipSamples.Receipt(MembershipSamples.Payments.FirstOrDefault(p => p.Id == id) ?? MembershipSamples.LaylaPayment));
}
