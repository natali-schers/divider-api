using Divider.Data;
using Divider.DTOs.Common;
using Divider.DTOs.Expense;
using Divider.Exceptions;
using Divider.Mappings;
using Divider.Models;
using Divider.Services.Helpers;
using Divider.Services.Interfaces;
using Divider.Services.Splitting;
using Microsoft.EntityFrameworkCore;

namespace Divider.Services;

public class ExpenseService : IExpenseService
{
    private readonly DividerDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IBalanceCalculatorService _balanceCalculator;
    private readonly Dictionary<SplitType, ISplitStrategy> _splitStrategies;
    private readonly TimeProvider _timeProvider;

    public ExpenseService(
        DividerDbContext context,
        ICurrentUserService currentUser,
        IBalanceCalculatorService balanceCalculator,
        IEnumerable<ISplitStrategy> splitStrategies,
        TimeProvider timeProvider)
    {
        _context = context;
        _currentUser = currentUser;
        _balanceCalculator = balanceCalculator;
        _splitStrategies = splitStrategies.ToDictionary(s => s.SplitType);
        _timeProvider = timeProvider;
    }

    public async Task<PagedResult<ExpenseDto>> GetAllAsync(
        Guid groupId,
        PaginationQuery? pagination = null,
        CancellationToken cancellationToken = default)
    {
        await _context.Groups.GetForMemberAsync(groupId, _currentUser.UserId, cancellationToken);

        var query = _context.Expenses.Where(e => e.GroupId == groupId);
        var totalCount = await query.CountAsync(cancellationToken);

        // O Id desempata despesas com a mesma data, para a paginação ser estável.
        IQueryable<Expense> page = query.OrderBy(e => e.Date).ThenBy(e => e.Id);

        if (pagination is { IsPaged: true })
        {
            var (skip, take) = pagination.ToSkipTake();
            page = page.Skip(skip).Take(take);
        }

        var items = await page
            .Select(ExpenseMappings.Projection)
            .ToListAsync(cancellationToken);

        return new PagedResult<ExpenseDto>(items, totalCount);
    }

    public async Task<ExpenseDto> CreateAsync(
        Guid groupId,
        CreateExpenseDto request,
        CancellationToken cancellationToken = default)
    {
        var group = await _context.Groups.GetForMemberAsync(groupId, _currentUser.UserId, cancellationToken);

        if (!_splitStrategies.TryGetValue(request.SplitType, out var splitStrategy))
        {
            throw new BusinessRuleException($"Tipo de divisão não suportado: {request.SplitType}.");
        }

        if (!group.Members.Any(m => m.Id == request.PaidByMemberId))
        {
            throw new BusinessRuleException("O membro pagador não pertence a esse grupo.");
        }

        var memberIds = group.Members.Select(m => m.Id).ToList();

        var expense = new Expense
        {
            Id = Guid.NewGuid(),
            GroupId = groupId,
            Description = request.Description.Trim(),
            Amount = request.Amount,
            Date = _timeProvider.GetUtcNow().UtcDateTime,
            PaidByMemberId = request.PaidByMemberId,
            SplitType = request.SplitType,
            Splits = splitStrategy.Split(request.Amount, memberIds).ToList(),
        };

        _context.Expenses.Add(expense);
        await _context.SaveChangesAsync(cancellationToken);

        return expense.ToDto();
    }

    public async Task DeleteAsync(Guid groupId, Guid expenseId, CancellationToken cancellationToken = default)
    {
        var currentUserId = _currentUser.UserId;
        var group = await _context.Groups.GetForMemberAsync(groupId, currentUserId, cancellationToken);

        var expense = await _context.Expenses
            .FirstOrDefaultAsync(e => e.Id == expenseId && e.GroupId == groupId, cancellationToken)
            ?? throw new NotFoundException("Despesa não encontrada.");

        var currentMemberId = group.Members.First(m => m.UserId == currentUserId).Id;

        if (expense.PaidByMemberId != currentMemberId)
        {
            throw new ForbiddenException("Apenas o membro que pagou a despesa pode deletá-la.");
        }

        _context.Expenses.Remove(expense);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<SettlementDto>> GetSettlementsAsync(Guid groupId, CancellationToken cancellationToken = default)
    {
        var group = await _context.Groups.GetForMemberAsync(groupId, _currentUser.UserId, cancellationToken);

        var expenses = await _context.Expenses
            .Where(e => e.GroupId == groupId)
            .Include(e => e.Splits)
            .ToListAsync(cancellationToken);

        var memberIds = group.Members.Select(m => m.Id).ToList();
        var netBalances = _balanceCalculator.CalculateNetBalances(memberIds, expenses);
        var settlements = _balanceCalculator.SimplifyDebts(netBalances);

        return settlements
            .Select(s => new SettlementDto
            {
                FromMemberId = s.FromMemberId,
                ToMemberId = s.ToMemberId,
                Amount = s.Amount,
            })
            .ToList();
    }
}
