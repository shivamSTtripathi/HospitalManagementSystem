namespace HMS.Domain.Enums;

/// <summary>
/// Employment status for hospital staff members.
/// </summary>
public enum StaffEmploymentStatus
{
    Active = 1,
    OnLeave = 2,
    Suspended = 3,
    Resigned = 4
}

/// <summary>
/// Review status for potential duplicate patient records detected during registration.
/// </summary>
public enum DuplicateReviewStatus
{
    PendingReview = 1,
    ConfirmedDistinct = 2,
    ResolvedMergedReference = 3,
    Dismissed = 4
}
