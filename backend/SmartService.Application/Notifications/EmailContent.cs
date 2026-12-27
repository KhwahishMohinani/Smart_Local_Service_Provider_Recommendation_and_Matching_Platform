namespace SmartService.Application.Notifications;

internal sealed record EmailDetail(string Label, string Value);

internal sealed record EmailAction(string Label, string Url);

internal sealed record EmailContent(
    string Subject,
    string Heading,
    IReadOnlyList<string> Paragraphs,
    IReadOnlyList<EmailDetail> Details,
    EmailAction? Action = null,
    string? Code = null,
    string? Footnote = null);
