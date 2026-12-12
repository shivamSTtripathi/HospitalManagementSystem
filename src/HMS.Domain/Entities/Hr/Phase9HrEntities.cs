using HMS.Domain.Common;
using HMS.Domain.Entities.Organization;
using HMS.Domain.Entities.Staff;
using HMS.Domain.Enums;

namespace HMS.Domain.Entities.Hr;

public sealed class StaffLeaveRequest : HospitalScopedEntity
{
    public Guid BranchId { get; set; }
    public Guid StaffMemberId { get; set; }
    public LeaveType LeaveType { get; set; } = LeaveType.Casual;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public int DaysCount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public LeaveRequestStatus Status { get; set; } = LeaveRequestStatus.Pending;
    public string? DecidedBy { get; set; }
    public DateTime? DecidedAtUtc { get; set; }
    public string? DecisionNotes { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch Branch { get; set; } = null!;
    public StaffMember StaffMember { get; set; } = null!;
}

public sealed class SalaryStructure : HospitalScopedEntity
{
    public Guid StaffMemberId { get; set; }
    public decimal BasicSalary { get; set; }
    public decimal HraAllowance { get; set; }
    public decimal MedicalAllowance { get; set; }
    public decimal OtherAllowances { get; set; }
    public decimal TaxDeduction { get; set; }
    public decimal PfDeduction { get; set; }
    public decimal NetMonthlyPay { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public bool IsActive { get; set; } = true;

    public Hospital Hospital { get; set; } = null!;
    public StaffMember StaffMember { get; set; } = null!;
}

public sealed class PayrollRun : HospitalScopedEntity
{
    public Guid? BranchId { get; set; }
    public string PayrollNumber { get; set; } = string.Empty;
    public int Year { get; set; }
    public int Month { get; set; }
    public PayrollRunStatus Status { get; set; } = PayrollRunStatus.Processed;
    public decimal TotalGrossPay { get; set; }
    public decimal TotalDeductions { get; set; }
    public decimal TotalNetPay { get; set; }
    public DateTime ProcessedAtUtc { get; set; } = DateTime.UtcNow;
    public string? ProcessedBy { get; set; }

    public Hospital Hospital { get; set; } = null!;
    public HospitalBranch? Branch { get; set; }
    public ICollection<Payslip> Payslips { get; set; } = [];
}

public sealed class Payslip : BaseEntity
{
    public Guid PayrollRunId { get; set; }
    public Guid StaffMemberId { get; set; }
    public int WorkingDays { get; set; } = 30;
    public int UnpaidLeaveDays { get; set; }
    public decimal GrossEarnings { get; set; }
    public decimal TotalDeductions { get; set; }
    public decimal NetPay { get; set; }

    public PayrollRun PayrollRun { get; set; } = null!;
    public StaffMember StaffMember { get; set; } = null!;
}
