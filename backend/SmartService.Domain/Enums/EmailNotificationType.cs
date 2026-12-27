namespace SmartService.Domain.Enums;

public enum EmailNotificationType
{
    PasswordReset = 0,
    PasswordChanged = 1,
    OfferCreated = 2,
    NoProviderFound = 3,
    BookingConfirmed = 4,
    BookingCancelledByCustomer = 5,
    BookingCancelledByProvider = 6,
    BookingMissedForCustomer = 7,
    BookingMissedForProvider = 8,
    BookingCompleted = 9,
    BookingPaid = 10,
    StartCodeIssued = 11
}
