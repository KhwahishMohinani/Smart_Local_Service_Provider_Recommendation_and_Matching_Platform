using System.Globalization;
using SmartService.Application.Auth;
using SmartService.Application.Bookings;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.Notifications;

internal sealed class EmailTemplates
{
    private static readonly CultureInfo IndianCulture = CultureInfo.GetCultureInfo("en-IN");

    private readonly EmailSettings _settings;

    public EmailTemplates(EmailSettings settings)
    {
        _settings = settings;
    }

    public EmailContent PasswordReset(string userId, string token)
    {
        var url = _settings.LinkTo(
            $"reset-password?userId={Uri.EscapeDataString(userId)}&token={Uri.EscapeDataString(token)}");
        var minutes = (int)PasswordResetRules.TokenLifetime.TotalMinutes;
        return new EmailContent(
            "Reset your password",
            "Reset your password",
            [$"We received a request to reset your password. This link expires in {minutes} minutes."],
            [],
            new EmailAction("Reset password", url),
            Footnote: "If you didn't ask for this, you can ignore this email. Your password will stay the same.");
    }

    public EmailContent PasswordChanged() =>
        new(
            "Your password was changed",
            "Your password was changed",
            ["The password for your account was just changed."],
            [],
            Action("Sign in", "login"),
            Footnote: "If you didn't make this change, reset your password again right away.");

    public EmailContent OfferCreated(RequestOffer offer, DateTime expiresAtLocal)
    {
        var request = offer.ServiceRequest;
        return new EmailContent(
            $"New job request: {request.Service.Name}",
            "You have a new job request",
            [$"Please accept or decline this request by {FormatTime(expiresAtLocal)}."],
            [
                new EmailDetail("Service", request.Service.Name),
                new EmailDetail("When", FormatSlot(request.PreferredDate.ToDateTime(request.PreferredTime))),
                new EmailDetail("Address", request.Address),
                new EmailDetail("Price", FormatPrice(request.Service.CustomerPrice))
            ],
            Action("View request", "offers"));
    }

    public EmailContent NoProviderFound(ServiceRequest request) =>
        new(
            $"No provider available for {request.Service.Name}",
            "We couldn't find a provider",
            ["No provider was available for your request. You can edit the request and choose another time."],
            [
                new EmailDetail("Service", request.Service.Name),
                new EmailDetail("When", FormatSlot(request.PreferredDate.ToDateTime(request.PreferredTime)))
            ],
            Action("View request", $"requests/{request.Id}"));

    public EmailContent BookingConfirmed(Booking booking) =>
        new(
            $"Booking confirmed: {booking.Service.Name}",
            "Your booking is confirmed",
            [$"{booking.ProviderProfile.BusinessName} has accepted your request."],
            CustomerDetails(booking),
            CustomerBookingAction(booking),
            Footnote:
                $"Your start code will be available {(int)BookingStartRules.EarlyArrival.TotalMinutes} minutes before the booked time.");

    public EmailContent BookingCancelledByCustomer(Booking booking) =>
        new(
            $"Job cancelled: {booking.Service.Name}",
            "The customer cancelled this job",
            ["This job has been cancelled and the time slot is free again."],
            ProviderDetails(booking),
            ProviderBookingAction(booking));

    public EmailContent BookingCancelledByProvider(Booking booking)
    {
        var nextStep = booking.ServiceRequest.Status switch
        {
            ServiceRequestStatus.Matching => "We're looking for another provider for your request.",
            ServiceRequestStatus.Booked => "Another provider has already accepted your request.",
            _ => "Open your request to see its current status."
        };

        return new EmailContent(
            $"Booking cancelled: {booking.Service.Name}",
            "Your provider cancelled this booking",
            [$"{booking.ProviderProfile.BusinessName} can no longer take this job.", nextStep],
            CustomerDetails(booking),
            Action("View request", $"requests/{booking.ServiceRequestId}"));
    }

    public EmailContent BookingMissedForCustomer(Booking booking) =>
        new(
            $"Booking closed: {booking.Service.Name}",
            "Your booking was closed",
            ["This job wasn't started in time, so the booking was cancelled. You can send a new request whenever you're ready."],
            CustomerDetails(booking),
            CustomerBookingAction(booking));

    public EmailContent BookingMissedForProvider(Booking booking) =>
        new(
            $"Job closed: {booking.Service.Name}",
            "This job was closed",
            ["This job wasn't started in time, so the booking was cancelled."],
            ProviderDetails(booking),
            ProviderBookingAction(booking));

    public EmailContent BookingCompleted(Booking booking) =>
        new(
            $"Job completed: {booking.Service.Name}",
            "Your job is complete",
            [$"{booking.ProviderProfile.BusinessName} marked this job as completed. Please pay the provider offline if you haven't already."],
            CustomerDetails(booking),
            CustomerBookingAction(booking));

    public EmailContent BookingPaid(Booking booking) =>
        new(
            $"Payment recorded: {booking.Service.Name}",
            "Your payment was recorded",
            ["Thanks for using our service. You can now rate this job to help other customers."],
            CustomerDetails(booking),
            new EmailAction("Rate this job", _settings.LinkTo($"bookings/{booking.Id}")));

    public EmailContent StartCode(Booking booking, string code) =>
        new(
            $"Your start code for {booking.Service.Name}",
            "Your job is about to start",
            [$"Share this code with {booking.ProviderProfile.BusinessName} when they arrive."],
            CustomerDetails(booking),
            CustomerBookingAction(booking),
            Code: code,
            Footnote: $"This code is valid until {FormatTime(BookingStartRules.WindowClosesAt(booking.SlotEnd))}. Only share it with your provider in person.");

    private EmailAction CustomerBookingAction(Booking booking) => Action("View booking", $"bookings/{booking.Id}");

    private EmailAction ProviderBookingAction(Booking booking) => Action("View job", $"jobs/{booking.Id}");

    private EmailAction Action(string label, string path) => new(label, _settings.LinkTo(path));

    private static IReadOnlyList<EmailDetail> CustomerDetails(Booking booking) =>
    [
        new EmailDetail("Service", booking.Service.Name),
        new EmailDetail("Provider", booking.ProviderProfile.BusinessName),
        new EmailDetail("When", FormatSlot(booking.SlotStart)),
        new EmailDetail("Address", booking.ServiceRequest.Address),
        new EmailDetail("Price", FormatPrice(booking.Price))
    ];

    private static IReadOnlyList<EmailDetail> ProviderDetails(Booking booking) =>
    [
        new EmailDetail("Service", booking.Service.Name),
        new EmailDetail("When", FormatSlot(booking.SlotStart)),
        new EmailDetail("Address", booking.ServiceRequest.Address)
    ];

    private static string FormatSlot(DateTime slotStart) =>
        slotStart.ToString("ddd, d MMM yyyy 'at' h:mm tt", CultureInfo.InvariantCulture);

    private static string FormatTime(DateTime time) => time.ToString("h:mm tt", CultureInfo.InvariantCulture);

    private static string FormatPrice(decimal price) =>
        "₹" + price.ToString(price % 1 == 0 ? "N0" : "N2", IndianCulture);
}
