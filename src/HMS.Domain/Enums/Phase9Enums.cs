namespace HMS.Domain.Enums;

public enum OperatingTheatreStatus
{
    Available = 1,
    InUse = 2,
    Cleaning = 3,
    Maintenance = 4
}

public enum SurgeryStatus
{
    Scheduled = 1,
    PreOpChecklistDone = 2,
    InProgress = 3,
    Recovery = 4,
    Completed = 5,
    Cancelled = 6
}

public enum BloodScreeningStatus
{
    Pending = 1,
    SafeCleared = 2,
    ReactiveQuarantined = 3
}

public enum BloodBagStatus
{
    Quarantined = 1,
    Available = 2,
    Reserved = 3,
    Issued = 4,
    Expired = 5,
    Discarded = 6
}

public enum LeaveType
{
    Casual = 1,
    Sick = 2,
    Earned = 3,
    Maternity = 4,
    Unpaid = 5
}

public enum LeaveRequestStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3,
    Cancelled = 4
}

public enum PayrollRunStatus
{
    Draft = 1,
    Processed = 2,
    Paid = 3
}

public enum AmbulanceStatus
{
    Available = 1,
    OnTrip = 2,
    Maintenance = 3
}

public enum AmbulanceTripStatus
{
    Requested = 1,
    Dispatched = 2,
    Completed = 3,
    Cancelled = 4
}

public enum EquipmentStatus
{
    Operational = 1,
    UnderMaintenance = 2,
    OutOfService = 3
}

public enum MaintenanceTicketStatus
{
    Open = 1,
    InProgress = 2,
    Resolved = 3,
    Closed = 4
}

public enum TelemedicineSessionStatus
{
    Scheduled = 1,
    WaitingRoom = 2,
    InSession = 3,
    Completed = 4,
    Cancelled = 5
}
