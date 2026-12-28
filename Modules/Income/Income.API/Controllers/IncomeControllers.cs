using Income.Application.DTOs;
using Income.Application.Interfaces;
using Income.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Income.API.Controllers;

[ApiController]
[Route("api/income/records")]
public sealed class IncomeRecordsController : ControllerBase
{
    private readonly IIncomeRecordService _service;

    public IncomeRecordsController(IIncomeRecordService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<IncomeRecordDto>>> List(
        [FromQuery] short? fiscalYear, [FromQuery] IncomeCategory? category, CancellationToken ct)
        => Ok(await _service.ListAsync(fiscalYear, category, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<IncomeRecordDto>> GetById(Guid id, CancellationToken ct)
        => Ok(await _service.GetByIdAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<IncomeRecordDto>> Create([FromBody] SaveIncomeRecordRequest request, CancellationToken ct)
    {
        var created = await _service.CreateAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<IncomeRecordDto>> Update(Guid id, [FromBody] SaveIncomeRecordRequest request, CancellationToken ct)
        => Ok(await _service.UpdateAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct);
        return NoContent();
    }
}

[ApiController]
[Route("api/income/employment-histories")]
public sealed class EmploymentHistoriesController : ControllerBase
{
    private readonly IEmploymentHistoryService _service;

    public EmploymentHistoriesController(IEmploymentHistoryService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EmploymentHistoryDto>>> List(CancellationToken ct)
        => Ok(await _service.ListAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<EmploymentHistoryDto>> GetById(Guid id, CancellationToken ct)
        => Ok(await _service.GetByIdAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<EmploymentHistoryDto>> Create([FromBody] SaveEmploymentHistoryRequest request, CancellationToken ct)
    {
        var created = await _service.CreateAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<EmploymentHistoryDto>> Update(Guid id, [FromBody] SaveEmploymentHistoryRequest request, CancellationToken ct)
        => Ok(await _service.UpdateAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct);
        return NoContent();
    }
}

[ApiController]
[Route("api/income/salary-breakdowns")]
public sealed class SalaryBreakdownsController : ControllerBase
{
    private readonly ISalaryBreakdownService _service;

    public SalaryBreakdownsController(ISalaryBreakdownService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SalaryBreakdownProfileDto>>> List(CancellationToken ct)
        => Ok(await _service.ListAsync(ct));

    [HttpGet("current")]
    public async Task<ActionResult<SalaryBreakdownProfileDto>> GetCurrent(CancellationToken ct)
    {
        var current = await _service.GetCurrentAsync(ct);
        return current is null ? NotFound() : Ok(current);
    }

    [HttpPost]
    public async Task<ActionResult<SalaryBreakdownProfileDto>> Create([FromBody] SaveSalaryBreakdownRequest request, CancellationToken ct)
    {
        var created = await _service.CreateAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<SalaryBreakdownProfileDto>> Update(Guid id, [FromBody] SaveSalaryBreakdownRequest request, CancellationToken ct)
        => Ok(await _service.UpdateAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct);
        return NoContent();
    }
}
