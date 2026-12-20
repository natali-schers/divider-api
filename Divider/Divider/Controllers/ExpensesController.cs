using Divider.DTOs.Common;
using Divider.DTOs.Expense;
using Divider.Infrastructure;
using Divider.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Divider.Controllers;

[ApiController]
[Route("api/groups/{groupId:guid}/expenses")]
[Authorize]
public class ExpensesController : ControllerBase
{
    private readonly IExpenseService _expenseService;

    public ExpensesController(IExpenseService expenseService) => _expenseService = expenseService;

    // GET /api/groups/{groupId}/expenses?page=&pageSize=
    /// <summary>
    /// Lista as despesas do grupo em ordem de data. A paginação é opcional: sem
    /// <c>page</c> e <c>pageSize</c>, vêm todas. O total fica no header <c>X-Total-Count</c>.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<ExpenseDto>>> GetExpenses(
        Guid groupId,
        [FromQuery] PaginationQuery pagination,
        CancellationToken cancellationToken)
    {
        var result = await _expenseService.GetAllAsync(groupId, pagination, cancellationToken);
        Response.Headers[CustomHeaders.TotalCount] = result.TotalCount.ToString();
        return Ok(result.Items);
    }

    // POST /api/groups/{groupId}/expenses
    [HttpPost]
    [ProducesResponseType<ExpenseDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ExpenseDto>> CreateExpense(
        Guid groupId,
        CreateExpenseDto request,
        CancellationToken cancellationToken)
    {
        var expense = await _expenseService.CreateAsync(groupId, request, cancellationToken);
        return CreatedAtAction(nameof(GetExpenses), new { groupId }, expense);
    }

    // DELETE /api/groups/{groupId}/expenses/{expenseId}
    [HttpDelete("{expenseId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteExpense(Guid groupId, Guid expenseId, CancellationToken cancellationToken)
    {
        await _expenseService.DeleteAsync(groupId, expenseId, cancellationToken);
        return NoContent();
    }

    // GET /api/groups/{groupId}/expenses/settlements
    [HttpGet("settlements")]
    public async Task<ActionResult<List<SettlementDto>>> GetSettlements(Guid groupId, CancellationToken cancellationToken)
    {
        return Ok(await _expenseService.GetSettlementsAsync(groupId, cancellationToken));
    }
}
