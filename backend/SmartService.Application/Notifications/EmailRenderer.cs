using System.Net;
using System.Text;

namespace SmartService.Application.Notifications;

/// <summary>
/// Turns structured content into plain-text and HTML bodies. Every value is HTML-encoded.
/// </summary>
internal static class EmailRenderer
{
    public static EmailMessage Render(EmailRecipient recipient, EmailContent content, string appName) =>
        new(recipient, content.Subject, RenderText(recipient, content, appName), RenderHtml(recipient, content, appName));

    private static string RenderText(EmailRecipient recipient, EmailContent content, string appName)
    {
        var text = new StringBuilder();
        text.AppendLine(content.Heading).AppendLine();
        text.AppendLine($"Hi {recipient.Name},").AppendLine();
        foreach (var paragraph in content.Paragraphs)
        {
            text.AppendLine(paragraph).AppendLine();
        }

        if (content.Code is not null)
        {
            text.AppendLine($"Start code: {content.Code}").AppendLine();
        }

        foreach (var detail in content.Details)
        {
            text.AppendLine($"{detail.Label}: {detail.Value}");
        }

        if (content.Details.Count > 0)
        {
            text.AppendLine();
        }

        if (content.Action is not null)
        {
            text.AppendLine($"{content.Action.Label}: {content.Action.Url}").AppendLine();
        }

        if (content.Footnote is not null)
        {
            text.AppendLine(content.Footnote).AppendLine();
        }

        text.Append(appName);
        return text.ToString();
    }

    private static string RenderHtml(EmailRecipient recipient, EmailContent content, string appName)
    {
        var html = new StringBuilder();
        html.Append("<!DOCTYPE html><html><body style=\"margin:0;padding:24px;background:#f4efe6;font-family:'Segoe UI',Arial,sans-serif;color:#1d2a32;\">");
        html.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\"><tr><td align=\"center\">");
        html.Append("<table role=\"presentation\" width=\"560\" cellpadding=\"0\" cellspacing=\"0\" style=\"max-width:560px;width:100%;background:#fffdf8;border:1px solid #d9cfc0;border-radius:12px;\"><tr><td style=\"padding:32px;\">");
        html.Append($"<p style=\"margin:0 0 12px;color:#9b4318;font-size:13px;font-weight:700;letter-spacing:1px;text-transform:uppercase;\">{Encode(appName)}</p>");
        html.Append($"<h1 style=\"margin:0 0 20px;font-size:22px;\">{Encode(content.Heading)}</h1>");
        AppendParagraph(html, $"Hi {recipient.Name},");
        foreach (var paragraph in content.Paragraphs)
        {
            AppendParagraph(html, paragraph);
        }

        if (content.Code is not null)
        {
            html.Append($"<p style=\"margin:20px 0;padding:16px;background:#f4efe6;border-radius:8px;text-align:center;font-size:32px;font-weight:700;letter-spacing:8px;\">{Encode(content.Code)}</p>");
        }

        if (content.Details.Count > 0)
        {
            html.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"6\" cellspacing=\"0\" style=\"margin:16px 0;border-top:1px solid #d9cfc0;\">");
            foreach (var detail in content.Details)
            {
                html.Append("<tr>");
                html.Append($"<td style=\"color:#5d6c75;font-size:14px;border-bottom:1px solid #d9cfc0;width:35%;\">{Encode(detail.Label)}</td>");
                html.Append($"<td style=\"font-size:14px;font-weight:600;border-bottom:1px solid #d9cfc0;\">{Encode(detail.Value)}</td>");
                html.Append("</tr>");
            }

            html.Append("</table>");
        }

        if (content.Action is not null)
        {
            html.Append($"<p style=\"margin:24px 0;\"><a href=\"{Encode(content.Action.Url)}\" style=\"display:inline-block;padding:12px 20px;background:#c45c26;color:#ffffff;text-decoration:none;border-radius:8px;font-weight:600;\">{Encode(content.Action.Label)}</a></p>");
        }

        if (content.Footnote is not null)
        {
            html.Append($"<p style=\"margin:16px 0 0;color:#5d6c75;font-size:13px;line-height:1.5;\">{Encode(content.Footnote)}</p>");
        }

        html.Append("</td></tr></table></td></tr></table></body></html>");
        return html.ToString();
    }

    private static void AppendParagraph(StringBuilder html, string paragraph) =>
        html.Append($"<p style=\"margin:0 0 12px;font-size:15px;line-height:1.5;\">{Encode(paragraph)}</p>");

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
