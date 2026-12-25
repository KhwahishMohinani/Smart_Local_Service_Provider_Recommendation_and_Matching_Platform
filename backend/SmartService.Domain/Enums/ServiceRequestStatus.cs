namespace SmartService.Domain.Enums;

public enum ServiceRequestStatus
{
    Matching = 0,
    Cancelled = 1,
    Booked = 2,
    NoProviderFound = 3,
    Expired = 4
}
