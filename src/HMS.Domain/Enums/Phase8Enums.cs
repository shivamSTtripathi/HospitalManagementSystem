namespace HMS.Domain.Enums;

/// <summary>
/// Origin service category for a hospital bill or tax rule.
/// </summary>
public enum InvoiceCategory
{
    OPD = 1,
    IPD = 2,
    Laboratory = 3,
    Radiology = 4,
    Pharmacy = 5,
    Emergency = 6,
    Package = 7,
    Miscellaneous = 8
}

/// <summary>
/// Invoice financial approval &amp; collection lifecycle.
/// </summary>
public enum InvoiceStatus
{
    Draft = 1,
    Approved = 2,
    PartiallyPaid = 3,
    Paid = 4,
    Refunded = 5,
    Cancelled = 6
}

/// <summary>
/// Supported settlement tender modes for receipts and deposits.
/// </summary>
public enum PaymentMethod
{
    Cash = 1,
    Card = 2,
    UPI = 3,
    BankTransfer = 4,
    Cheque = 5,
    Insurance = 6,
    AdvanceDeposit = 7
}

/// <summary>
/// Classification of a monetary receipt, deposit application, or refund voucher.
/// </summary>
public enum PaymentTransactionType
{
    Payment = 1,
    AdvanceDeposit = 2,
    DepositApplication = 3,
    Refund = 4
}

/// <summary>
/// Insurance pre-authorization and claim adjudication lifecycle.
/// </summary>
public enum InsuranceClaimStatus
{
    PreAuthRequested = 1,
    PreAuthApproved = 2,
    PreAuthRejected = 3,
    ClaimSubmitted = 4,
    QueryRaised = 5,
    Approved = 6,
    Rejected = 7,
    Settled = 8
}

/// <summary>
/// Normal double-entry general ledger account classification.
/// </summary>
public enum AccountType
{
    Asset = 1,
    Liability = 2,
    Equity = 3,
    Revenue = 4,
    Expense = 5
}

/// <summary>
/// Posting status of an accounting journal entry. Posted journals are immutable.
/// </summary>
public enum JournalEntryStatus
{
    Draft = 1,
    Posted = 2
}
