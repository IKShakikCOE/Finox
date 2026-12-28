using Bank.Application.DTOs;
using Bank.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bank.API.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/banks")]
public sealed class BankController : ControllerBase
{
    private readonly IBankService _service;

    public BankController(IBankService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BankDto>>> GetBanks(CancellationToken ct)
        => Ok(await _service.GetBanksAsync(ct));

    [HttpGet("products")]
    public async Task<ActionResult<IReadOnlyList<BankProductDto>>> GetProducts(
        [FromQuery] string? category, [FromQuery] Guid? bankId, CancellationToken ct)
        => Ok(await _service.GetProductsAsync(category, bankId, ct));

    [HttpGet("profiles")]
    public async Task<ActionResult<IReadOnlyList<BankProfileDto>>> GetProfiles(CancellationToken ct)
        => Ok(await _service.GetProfilesAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BankProfileDto>> GetProfile(Guid id, CancellationToken ct)
        => Ok(await _service.GetProfileByIdAsync(id, ct));
}
