using Divider.Data;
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

    public ExpenseService(
        DividerDbContext context,
        ICurrentUserService currentUser,
        IBalanceCalculatorService balanceCalculator,
        IEnumerable<ISplitStrategy> splitStrategies)
    {
        _context = context;
        _currentUser = currentUser;
        _balanceCalculator = balanceCalculator;
        _splitStrategies = splitStrategies.ToDictionary(s => s.SplitType);
    }

    public async Task<List<ExpenseDto>> GetAllAsync(Guid groupId)
    {
        await _context.Groups.GetForMemberAsync(groupId, _currentUser.UserId);

        return await _context.Expenses
            .Where(e => e.GroupId == groupId)
            .Select(ExpenseMappings.Projection)
            .ToListAsync();
    }

    public async Task<ExpenseDto> CreateAsync(Guid groupId, CreateExpenseDto request)
    {
        var group = await _context.Groups.GetForMemberAsync(groupId, _currentUser.UserId);

        if (!Enum.TryParse<SplitType>(request.SplitType, ignoreCase: true, out var splitType)
            || !Enum.IsDefined(splitType)
            || !_splitStrategies.TryGetValue(splitType, out var splitStrategy))
        {
            throw new BusinessRuleException($"SplitType inválido: {request.SplitType}");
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
            Description = request.Description,
            Amount = request.Amount,
            Date = DateTime.UtcNow,
            PaidByMemberId = request.PaidByMemberId,
            SplitType = splitType,
            Splits = splitStrategy.Split(request.Amount, memberIds).ToList(),
        };

        _context.Expenses.Add(expense);
        await _context.SaveChangesAsync();

        return expense.ToDto();
    }

    public async Task DeleteAsync(Guid groupId, Guid expenseId)
    {
        var currentUserId = _currentUser.UserId;
        var group = await _context.Groups.GetForMemberAsync(groupId, currentUserId);

        var expense = await _context.Expenses
            .FirstOrDefaultAsync(e => e.Id == expenseId && e.GroupId == groupId)
            ?? throw new NotFoundException("Despesa não encontrada.");

        var currentMemberId = group.Members.First(m => m.UserId == currentUserId).Id;

        if (expense.PaidByMemberId != currentMemberId)
        {
            throw new ForbiddenException("Apenas o membro que pagou a despesa pode deletá-la.");
        }

        _context.Expenses.Remove(expense);
        await _context.SaveChangesAsync();
    }

    public async Task<List<SettlementDto>> GetSettlementsAsync(Guid groupId)
    {
        var group = await _context.Groups.GetForMemberAsync(groupId, _currentUser.UserId);

        var expenses = await _context.Expenses
            .Where(e => e.GroupId == groupId)
            .Include(e => e.Splits)
            .ToListAsync();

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
