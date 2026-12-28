using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Tracker.Application.DTOs.Debts;
using Tracker.Application.Interfaces;
using Tracker.Domain;

namespace Tracker.API.Controllers;

[ApiController]
[Route("api/debts")]
public sealed class DebtsController : ControllerBase
{
    private readonly IDebtService _debtService;

    public DebtsController(IDebtService debtService)
        => _debtService = debtService;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DebtDto>>> GetAll(
        [FromQuery] DebtType? type,
        [FromQuery] DebtStatus? status,
        CancellationToken ct)
        => Ok(await _debtService.GetAllAsync(type, status, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DebtDto>> GetById(Guid id, CancellationToken ct)
    {
        var debt = await _debtService.GetByIdAsync(id, ct);
        return debt is null ? NotFound() : Ok(debt);
    }

    [HttpGet("{id:guid}/repayments")]
    public async Task<ActionResult<IReadOnlyList<DebtRepaymentDto>>> GetRepayments(Guid id, CancellationToken ct)
        => Ok(await _debtService.GetRepaymentsAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<DebtDto>> Create([FromBody] CreateDebtRequest request, CancellationToken ct)
    {
        var created = await _debtService.CreateAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<DebtDto>> Update(Guid id, [FromBody] UpdateDebtRequest request, CancellationToken ct)
        => Ok(await _debtService.UpdateAsync(id, request, ct));

    [HttpPost("{id:guid}/settle")]
    public async Task<ActionResult<DebtDto>> Settle(Guid id, [FromBody] SettleDebtRequest request, CancellationToken ct)
        => Ok(await _debtService.SettleAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _debtService.DeleteAsync(id, ct);
        return NoContent();
    }
}
