using Microsoft.AspNetCore.Mvc;
using StripeLab.Application.Issuing.TopUps;

namespace StripeLab.Api.Controllers;

[ApiController]
[Route("api/issuing")]
public sealed class IssuingController(IssuingTopUpService topUps) : ControllerBase
{
    /// <summary>Current Issuing balance from Stripe (GET /v1/balance → issuing.available).</summary>
    [HttpGet("balance")]
    public Task<IssuingBalanceDto> GetBalance(CancellationToken ct) => topUps.GetBalanceAsync(ct);

    /// <summary>Top-ups saved in our database, newest first.</summary>
    [HttpGet("topups")]
    public Task<IReadOnlyList<IssuingTopUpDto>> ListTopUps(CancellationToken ct) => topUps.ListAsync(ct);

    /// <summary>Fund the Issuing balance with a test top-up (POST /v1/topups, destination_balance=issuing).</summary>
    [HttpPost("topups")]
    public async Task<ActionResult<IssuingTopUpDto>> CreateTopUp(
        CreateIssuingTopUpRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken ct)
    {
        var created = await topUps.CreateAsync(request, idempotencyKey, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    /// <summary>Re-read a top-up from Stripe and update its status in our database.</summary>
    [HttpPost("topups/{id:guid}/refresh")]
    public Task<IssuingTopUpDto> RefreshTopUp(Guid id, CancellationToken ct) => topUps.RefreshAsync(id, ct);
}
