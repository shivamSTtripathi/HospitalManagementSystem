namespace HMS.Domain.Enums;

/// <summary>
/// Urgency level for diagnostic Laboratory and Radiology orders.
/// </summary>
public enum DiagnosticPriority
{
    Routine = 1,
    Urgent = 2,
    Stat = 3
}

/// <summary>
/// Overall lifecycle state for a Laboratory order.
/// </summary>
public enum LabOrderStatus
{
    Ordered = 1,
    SampleCollected = 2,
    SampleRejected = 3,
    InProcessing = 4,
    ResultEntered = 5,
    Verified = 6,
    Approved = 7,
    Cancelled = 8
}

/// <summary>
/// Specimen tracking status per individual lab test line item.
/// </summary>
public enum LabSampleStatus
{
    Pending = 1,
    Collected = 2,
    Rejected = 3,
    InProcessing = 4,
    Completed = 5
}

/// <summary>
/// Result verification workflow stage per individual lab test line item.
/// </summary>
public enum LabResultStatus
{
    Pending = 1,
    Entered = 2,
    Verified = 3,
    Approved = 4
}

/// <summary>
/// Automated clinical range interpretation flag for numeric laboratory values.
/// </summary>
public enum LabAbnormalFlag
{
    Normal = 1,
    Low = 2,
    High = 3,
    CriticalLow = 4,
    CriticalHigh = 5,
    Abnormal = 6
}

/// <summary>
/// End-to-end Radiology order lifecycle status.
/// </summary>
public enum RadiologyOrderStatus
{
    Ordered = 1,
    Scheduled = 2,
    InProgress = 3,
    ImageAcquired = 4,
    ReportDrafted = 5,
    Verified = 6,
    Approved = 7,
    Cancelled = 8
}

/// <summary>
/// Radiology diagnostic report governance state.
/// </summary>
public enum RadiologyReportStatus
{
    Draft = 1,
    Verified = 2,
    Approved = 3
}
