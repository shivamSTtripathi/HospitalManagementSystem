using HMS.Domain.Common;
using HMS.Domain.Entities.Organization;
using HMS.Domain.Enums;

namespace HMS.Domain.Entities.Accounts;

/// <summary>
/// General Ledger Chart of Accounts node scoped per hospital.
/// </summary>
public sealed class Account : HospitalScopedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public AccountType AccountType { get; set; }
    public Guid? ParentAccountId { get; set; }
    public bool IsSystemAccount { get; set; }
    public bool IsActive { get; set; } = true;

    public Hospital Hospital { get; set; } = null!;
    public Account? ParentAccount { get; set; }
}

/// <summary>
/// Double-entry accounting journal header. Once Posted, totals and lines are strictly immutable.
/// </summary>
public sealed class JournalEntry : HospitalScopedEntity
{
    public Guid? BranchId { get; set; }
    public string JournalNumber { get; set; } = string.Empty;
    public DateTime EntryDateUtc { get; set; } = DateTime.UtcNow;
    public string? ReferenceType { get; set; }
    public Guid? ReferenceId { get; set; }
    public string? ReferenceNumber { get; set; }
    public string Description { get; set; } = string.Empty;
    public JournalEntryStatus Status { get; set; } = JournalEntryStatus.Posted;
    public decimal TotalDebit { get; set; }
    public decimal TotalCredit { get; set; }
    public DateTime? PostedAtUtc { get; set; }
    public string? PostedBy { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch? Branch { get; set; }
    public ICollection<JournalEntryLine> Lines { get; set; } = [];
}

/// <summary>
/// Individual debit or credit line belonging to a balanced JournalEntry.
/// </summary>
public sealed class JournalEntryLine : BaseEntity
{
    public Guid JournalEntryId { get; set; }
    public Guid AccountId { get; set; }
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public string? Description { get; set; }

    public JournalEntry JournalEntry { get; set; } = null!;
    public Account Account { get; set; } = null!;
}
