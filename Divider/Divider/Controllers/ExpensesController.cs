using Divider.DTOs.Expense;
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

    // GET /api/groups/{groupId}/expenses
    [HttpGet]
    public async Task<ActionResult<List<ExpenseDto>>> GetExpenses(Guid groupId)
    {
        return Ok(await _expenseService.GetAllAsync(groupId));
    }

    // POST /api/groups/{groupId}/expenses
    [HttpPost]
    [ProducesResponseType<ExpenseDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ExpenseDto>> CreateExpense(Guid groupId, CreateExpenseDto request)
    {
        var expense = await _expenseService.CreateAsync(groupId, request);
        return CreatedAtAction(nameof(GetExpenses), new { groupId }, expense);
    }

    // DELETE /api/groups/{groupId}/expenses/{expenseId}
    [HttpDelete("{expenseId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteExpense(Guid groupId, Guid expenseId)
    {
        await _expenseService.DeleteAsync(groupId, expenseId);
        return NoContent();
    }

    // GET /api/groups/{groupId}/expenses/settlements
    [HttpGet("settlements")]
    public async Task<ActionResult<List<SettlementDto>>> GetSettlements(Guid groupId)
    {
        return Ok(await _expenseService.GetSettlementsAsync(groupId));
    }
}
