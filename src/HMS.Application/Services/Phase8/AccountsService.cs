using HMS.Application.Common.Exceptions;
using HMS.Application.Common.Models;
using HMS.Application.DTOs;
using HMS.Application.Interfaces;
using HMS.Domain.Entities.Accounts;
using HMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace HMS.Application.Services.Phase8;

internal static class AccountingLedgerHelper
{
    public static readonly (string Code, string Name, AccountType Type)[] DefaultChart =
    [
        ("1000", "Cash on Hand", AccountType.Asset),
        ("1010", "Bank & Digital Clearing", AccountType.Asset),
        ("1100", "Patient Accounts Receivable", AccountType.Asset),
        ("1120", "Insurance & TPA Receivable", AccountType.Asset),
        ("2100", "Patient Advance Deposits", AccountType.Liability),
        ("2200", "Taxes & GST Payable", AccountType.Liability),
        ("3000", "Hospital Capital & Retained Earnings", AccountType.Equity),
        ("4000", "Hospital Operating Revenue", AccountType.Revenue),
        ("5000", "Patient Refunds & Allowances", AccountType.Expense)
    ];

    public static async Task<Dictionary<string, Account>> EnsureDefaultChartAsync(
        IApplicationDbContext dbContext,
        Guid hospitalId,
        CancellationToken ct)
    {
        var existing = await dbContext.Accounts
            .Where(a => a.HospitalId == hospitalId)
            .ToDictionaryAsync(a => a.Code, StringComparer.OrdinalIgnoreCase, ct);

        var added = false;
        foreach (var (code, name, type) in DefaultChart)
        {
            if (!existing.ContainsKey(code))
            {
                var acct = new Account
                {
                    HospitalId = hospitalId,
                    Code = code,
                    Name = name,
                    AccountType = type,
                    IsSystemAccount = true,
                    IsActive = true
                };
                dbContext.Accounts.Add(acct);
                existing[code] = acct;
                added = true;
            }
        }

        if (added)
            await dbContext.SaveChangesAsync(ct);

        return existing;
    }

    public static async Task<JournalEntry?> PostBalancedEntryAsync(
        IApplicationDbContext dbContext,
        INumberSequenceService sequenceService,
        Guid hospitalId,
        Guid? branchId,
        string referenceType,
        Guid? referenceId,
        string? referenceNumber,
        string description,
        IReadOnlyList<(string AccountCode, decimal Debit, decimal Credit, string? LineDesc)> lines,
        DateTime nowUtc,
        string actor,
        CancellationToken ct)
    {
        var nonZero = lines
            .Select(l => (l.AccountCode, Debit: Math.Round(l.Debit, 2), Credit: Math.Round(l.Credit, 2), l.LineDesc))
            .Where(l => l.Debit > 0m || l.Credit > 0m)
            .ToList();

        if (nonZero.Count == 0)
            return null;

        var totalDebit = nonZero.Sum(l => l.Debit);
        var totalCredit = nonZero.Sum(l => l.Credit);
        if (totalDebit != totalCredit || totalDebit <= 0m)
            throw new ConflictException($"Unbalanced accounting entry blocked: Debit {totalDebit:N2} != Credit {totalCredit:N2}.", "UNBALANCED_JOURNAL_ENTRY");

        var chart = await EnsureDefaultChartAsync(dbContext, hospitalId, ct);
        var hospitalCode = await dbContext.Hospitals.AsNoTracking()
            .Where(h => h.Id == hospitalId)
            .Select(h => h.Code)
            .FirstAsync(ct);

        var dateScope = nowUtc.ToString("yyyyMMdd");
        var journalNumber = await sequenceService.NextFormattedNumberAsync(
            hospitalId, "ACC_JOURNAL_NO", $"{hospitalCode}-JE-{dateScope}", dateScope, padWidth: 5, ct);

        var entry = new JournalEntry
        {
            HospitalId = hospitalId,
            BranchId = branchId,
            JournalNumber = journalNumber,
            EntryDateUtc = nowUtc,
            ReferenceType = referenceType,
            ReferenceId = referenceId,
            ReferenceNumber = referenceNumber,
            Description = description,
            Status = JournalEntryStatus.Posted,
            TotalDebit = totalDebit,
            TotalCredit = totalCredit,
            PostedAtUtc = nowUtc,
            PostedBy = actor
        };

        foreach (var line in nonZero)
        {
            entry.Lines.Add(new JournalEntryLine
            {
                AccountId = chart[line.AccountCode].Id,
                DebitAmount = line.Debit,
                CreditAmount = line.Credit,
                Description = line.LineDesc
            });
        }

        dbContext.JournalEntries.Add(entry);
        return entry;
    }
}

public sealed class AccountsService : IAccountsService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly ITenantScopeService _tenantScope;
    private readonly INumberSequenceService _sequenceService;
    private readonly ITransactionExecutor _txExecutor;
    private readonly IAuditService _auditService;
    private readonly IDateTimeProvider _dateTime;

    public AccountsService(
        IApplicationDbContext dbContext,
        ICurrentUserService currentUser,
        ITenantScopeService tenantScope,
        INumberSequenceService sequenceService,
        ITransactionExecutor txExecutor,
        IAuditService auditService,
        IDateTimeProvider dateTime)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _tenantScope = tenantScope;
        _sequenceService = sequenceService;
        _txExecutor = txExecutor;
        _auditService = auditService;
        _dateTime = dateTime;
    }

    public async Task<IReadOnlyList<AccountDto>> InitializeDefaultAccountsAsync(Guid hospitalId, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(hospitalId, "InitializeChartOfAccounts", cancellationToken);
        await _txExecutor.ExecuteSerializableAsync(
            ct => AccountingLedgerHelper.EnsureDefaultChartAsync(_dbContext, hospitalId, ct),
            cancellationToken);
        return await GetAccountsAsync(hospitalId, cancellationToken);
    }

    public async Task<IReadOnlyList<AccountDto>> GetAccountsAsync(Guid? hospitalId, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.Accounts.AsNoTracking().AsQueryable();
        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(a => allowed.Contains(a.HospitalId));
        }

        if (hospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(hospitalId.Value, "ListAccounts", cancellationToken);
            q = q.Where(a => a.HospitalId == hospitalId.Value);
        }

        var accounts = await q.OrderBy(a => a.Code).ToListAsync(cancellationToken);
        var accountIds = accounts.Select(a => a.Id).ToList();
        var lineSums = await _dbContext.JournalEntryLines.AsNoTracking()
            .Where(l => accountIds.Contains(l.AccountId) && l.JournalEntry.Status == JournalEntryStatus.Posted)
            .GroupBy(l => l.AccountId)
            .Select(g => new { AccountId = g.Key, Debit = g.Sum(x => x.DebitAmount), Credit = g.Sum(x => x.CreditAmount) })
            .ToDictionaryAsync(x => x.AccountId, cancellationToken);

        return accounts.Select(a =>
        {
            var dr = lineSums.TryGetValue(a.Id, out var s) ? s.Debit : 0m;
            var cr = lineSums.TryGetValue(a.Id, out var s2) ? s2.Credit : 0m;
            var net = a.AccountType is AccountType.Asset or AccountType.Expense ? dr - cr : cr - dr;
            return new AccountDto
            {
                Id = a.Id,
                HospitalId = a.HospitalId,
                Code = a.Code,
                Name = a.Name,
                AccountType = a.AccountType,
                ParentAccountId = a.ParentAccountId,
                IsSystemAccount = a.IsSystemAccount,
                IsActive = a.IsActive,
                CurrentNetBalance = net
            };
        }).ToList();
    }

    public async Task<AccountDto> CreateAccountAsync(CreateAccountRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "CreateAccount", cancellationToken);
        var code = request.Code.Trim().ToUpperInvariant();

        if (await _dbContext.Accounts.AnyAsync(a => a.HospitalId == request.HospitalId && a.Code == code, cancellationToken))
            throw new ConflictException($"Account code '{code}' already exists in this hospital.", "DUPLICATE_ACCOUNT_CODE");

        if (request.ParentAccountId.HasValue)
        {
            var parentOk = await _dbContext.Accounts.AnyAsync(
                a => a.Id == request.ParentAccountId.Value && a.HospitalId == request.HospitalId, cancellationToken);
            if (!parentOk) throw new ValidationAppException(["Parent account not found in the specified hospital."]);
        }

        var account = new Account
        {
            HospitalId = request.HospitalId,
            Code = code,
            Name = request.Name.Trim(),
            AccountType = request.AccountType,
            ParentAccountId = request.ParentAccountId,
            IsSystemAccount = false,
            IsActive = true
        };

        _dbContext.Accounts.Add(account);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.LogAuditAsync(
            "ACCOUNTS", "ACCOUNT_CREATED", "Account", account.Id.ToString(),
            $"Created GL account {account.Code} - {account.Name} ({account.AccountType})",
            AuditActionStatus.Success, hospitalId: request.HospitalId, cancellationToken: cancellationToken);

        return new AccountDto
        {
            Id = account.Id,
            HospitalId = account.HospitalId,
            Code = account.Code,
            Name = account.Name,
            AccountType = account.AccountType,
            ParentAccountId = account.ParentAccountId,
            IsSystemAccount = account.IsSystemAccount,
            IsActive = account.IsActive,
            CurrentNetBalance = 0m
        };
    }

    public async Task<PagedResult<JournalEntryDto>> GetJournalEntriesAsync(JournalListQuery query, CancellationToken cancellationToken = default)
    {
        var q = _dbContext.JournalEntries.AsNoTracking()
            .Include(j => j.Lines).ThenInclude(l => l.Account)
            .AsQueryable();

        if (!_currentUser.IsSuperAdmin)
        {
            var allowed = _currentUser.AssignedHospitalIds;
            q = q.Where(j => allowed.Contains(j.HospitalId));
        }

        if (query.HospitalId.HasValue)
        {
            await _tenantScope.EnsureHospitalAccessAsync(query.HospitalId.Value, "ListJournalEntries", cancellationToken);
            q = q.Where(j => j.HospitalId == query.HospitalId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.ReferenceType))
            q = q.Where(j => j.ReferenceType == query.ReferenceType);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(j => j.JournalNumber.Contains(s) || j.Description.Contains(s));
        }

        var total = await q.CountAsync(cancellationToken);
        var entries = await q
            .OrderByDescending(j => j.EntryDateUtc)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<JournalEntryDto>
        {
            Items = entries.Select(MapJournalDto).ToList(),
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<JournalEntryDto> PostJournalEntryAsync(CreateJournalEntryRequest request, CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(request.HospitalId, "PostJournalEntry", cancellationToken);
        if (request.BranchId.HasValue)
            await _tenantScope.EnsureBranchAccessAsync(request.HospitalId, request.BranchId.Value, "PostJournalEntry", cancellationToken);

        var totalDebit = Math.Round(request.Lines.Sum(l => l.DebitAmount), 2);
        var totalCredit = Math.Round(request.Lines.Sum(l => l.CreditAmount), 2);
        if (totalDebit != totalCredit || totalDebit <= 0m)
            throw new ConflictException($"Double-entry journal out of balance (Debit {totalDebit:N2} vs Credit {totalCredit:N2}).", "UNBALANCED_JOURNAL_ENTRY");

        var now = request.EntryDateUtc?.ToUniversalTime() ?? _dateTime.UtcNow;
        var actor = _currentUser.UserName ?? _currentUser.UserId ?? "system";

        var entryId = await _txExecutor.ExecuteSerializableAsync(async ct =>
        {
            var hospital = await _dbContext.Hospitals.AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == request.HospitalId && h.IsActive, ct)
                ?? throw new ValidationAppException(["Hospital not found or inactive."]);

            var requestedAccountIds = request.Lines.Select(l => l.AccountId).Distinct().ToList();
            var validCount = await _dbContext.Accounts.CountAsync(
                a => requestedAccountIds.Contains(a.Id) && a.HospitalId == request.HospitalId && a.IsActive, ct);
            if (validCount != requestedAccountIds.Count)
                throw new ValidationAppException(["One or more GL accounts are invalid or belong to another hospital."]);

            var dateScope = now.ToString("yyyyMMdd");
            var journalNumber = await _sequenceService.NextFormattedNumberAsync(
                request.HospitalId, "ACC_JOURNAL_NO", $"{hospital.Code}-JE-{dateScope}", dateScope, padWidth: 5, ct);

            var entry = new JournalEntry
            {
                HospitalId = request.HospitalId,
                BranchId = request.BranchId,
                JournalNumber = journalNumber,
                EntryDateUtc = now,
                ReferenceType = "Manual",
                ReferenceNumber = request.ReferenceNumber?.Trim(),
                Description = request.Description.Trim(),
                Status = JournalEntryStatus.Posted,
                TotalDebit = totalDebit,
                TotalCredit = totalCredit,
                PostedAtUtc = _dateTime.UtcNow,
                PostedBy = actor
            };

            foreach (var line in request.Lines)
            {
                entry.Lines.Add(new JournalEntryLine
                {
                    AccountId = line.AccountId,
                    DebitAmount = Math.Round(line.DebitAmount, 2),
                    CreditAmount = Math.Round(line.CreditAmount, 2),
                    Description = line.Description?.Trim()
                });
            }

            _dbContext.JournalEntries.Add(entry);
            await _dbContext.SaveChangesAsync(ct);
            return entry.Id;
        }, cancellationToken);

        var saved = await _dbContext.JournalEntries.AsNoTracking()
            .Include(j => j.Lines).ThenInclude(l => l.Account)
            .FirstAsync(j => j.Id == entryId, cancellationToken);

        await _auditService.LogAuditAsync(
            "ACCOUNTS", "JOURNAL_ENTRY_POSTED", "JournalEntry", saved.Id.ToString(),
            $"Posted journal {saved.JournalNumber} (DR/CR {saved.TotalDebit:N2})",
            AuditActionStatus.Success, hospitalId: request.HospitalId, branchId: request.BranchId, cancellationToken: cancellationToken);

        return MapJournalDto(saved);
    }

    public async Task<TrialBalanceReportDto> GetTrialBalanceAsync(
        Guid hospitalId,
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken = default)
    {
        await _tenantScope.EnsureHospitalAccessAsync(hospitalId, "ViewTrialBalance", cancellationToken);
        await AccountingLedgerHelper.EnsureDefaultChartAsync(_dbContext, hospitalId, cancellationToken);

        var accounts = await _dbContext.Accounts.AsNoTracking()
            .Where(a => a.HospitalId == hospitalId)
            .OrderBy(a => a.Code)
            .ToListAsync(cancellationToken);

        var linesQuery = _dbContext.JournalEntryLines.AsNoTracking()
            .Where(l => l.JournalEntry.HospitalId == hospitalId && l.JournalEntry.Status == JournalEntryStatus.Posted);

        if (fromDate.HasValue)
        {
            var fromUtc = fromDate.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            linesQuery = linesQuery.Where(l => l.JournalEntry.EntryDateUtc >= fromUtc);
        }
        if (toDate.HasValue)
        {
            var toUtc = toDate.Value.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
            linesQuery = linesQuery.Where(l => l.JournalEntry.EntryDateUtc <= toUtc);
        }

        var sums = await linesQuery
            .GroupBy(l => l.AccountId)
            .Select(g => new { AccountId = g.Key, Debit = g.Sum(x => x.DebitAmount), Credit = g.Sum(x => x.CreditAmount) })
            .ToDictionaryAsync(x => x.AccountId, cancellationToken);

        var rows = new List<TrialBalanceRowDto>();
        foreach (var acct in accounts)
        {
            var dr = sums.TryGetValue(acct.Id, out var s) ? s.Debit : 0m;
            var cr = s?.Credit ?? 0m;
            var net = dr - cr;
            rows.Add(new TrialBalanceRowDto
            {
                AccountId = acct.Id,
                AccountCode = acct.Code,
                AccountName = acct.Name,
                AccountType = acct.AccountType,
                TotalDebit = dr,
                TotalCredit = cr,
                DebitBalance = net > 0m ? net : 0m,
                CreditBalance = net < 0m ? Math.Abs(net) : 0m
            });
        }

        var grandDr = rows.Sum(r => r.TotalDebit);
        var grandCr = rows.Sum(r => r.TotalCredit);

        return new TrialBalanceReportDto
        {
            HospitalId = hospitalId,
            FromDate = fromDate,
            ToDate = toDate,
            GrandTotalDebit = grandDr,
            GrandTotalCredit = grandCr,
            IsBalanced = grandDr == grandCr,
            Rows = rows
        };
    }

    public async Task<FinancialStatementsDto> GetFinancialStatementsAsync(
        Guid hospitalId,
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken = default)
    {
        var tb = await GetTrialBalanceAsync(hospitalId, fromDate, toDate, cancellationToken);

        decimal totalRevenue = tb.Rows.Where(r => r.AccountType == AccountType.Revenue).Sum(r => r.TotalCredit - r.TotalDebit);
        decimal totalExpense = tb.Rows.Where(r => r.AccountType == AccountType.Expense).Sum(r => r.TotalDebit - r.TotalCredit);
        decimal netIncome = totalRevenue - totalExpense;

        decimal totalAssets = tb.Rows.Where(r => r.AccountType == AccountType.Asset).Sum(r => r.TotalDebit - r.TotalCredit);
        decimal totalLiabilities = tb.Rows.Where(r => r.AccountType == AccountType.Liability).Sum(r => r.TotalCredit - r.TotalDebit);
        decimal totalEquity = tb.Rows.Where(r => r.AccountType == AccountType.Equity).Sum(r => r.TotalCredit - r.TotalDebit) + netIncome;

        var invoices = _dbContext.Invoices.AsNoTracking()
            .Where(i => i.HospitalId == hospitalId && i.Status != InvoiceStatus.Draft && i.Status != InvoiceStatus.Cancelled);

        return new FinancialStatementsDto
        {
            HospitalId = hospitalId,
            FromDate = fromDate,
            ToDate = toDate,
            TotalRevenue = totalRevenue,
            TotalExpense = totalExpense,
            NetIncome = netIncome,
            TotalAssets = totalAssets,
            TotalLiabilities = totalLiabilities,
            TotalEquityIncludingNetIncome = totalEquity,
            TotalBilledAmount = await invoices.SumAsync(i => (decimal?)i.TotalAmount, cancellationToken) ?? 0m,
            TotalCollectedAmount = await invoices.SumAsync(i => (decimal?)i.PaidAmount, cancellationToken) ?? 0m,
            TotalRefundedAmount = await invoices.SumAsync(i => (decimal?)i.RefundedAmount, cancellationToken) ?? 0m,
            TotalOutstandingReceivables = await invoices.SumAsync(i => (decimal?)i.BalanceDue, cancellationToken) ?? 0m
        };
    }

    private static JournalEntryDto MapJournalDto(JournalEntry j) => new()
    {
        Id = j.Id,
        HospitalId = j.HospitalId,
        BranchId = j.BranchId,
        JournalNumber = j.JournalNumber,
        EntryDateUtc = j.EntryDateUtc,
        ReferenceType = j.ReferenceType,
        ReferenceId = j.ReferenceId,
        ReferenceNumber = j.ReferenceNumber,
        Description = j.Description,
        Status = j.Status,
        TotalDebit = j.TotalDebit,
        TotalCredit = j.TotalCredit,
        PostedAtUtc = j.PostedAtUtc,
        PostedBy = j.PostedBy,
        Lines = j.Lines.Select(l => new JournalEntryLineDto
        {
            Id = l.Id,
            AccountId = l.AccountId,
            AccountCode = l.Account.Code,
            AccountName = l.Account.Name,
            AccountType = l.Account.AccountType,
            DebitAmount = l.DebitAmount,
            CreditAmount = l.CreditAmount,
            Description = l.Description
        }).ToList()
    };
}
