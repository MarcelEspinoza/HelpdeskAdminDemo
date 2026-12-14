namespace HelpdeskAdmin.Api.Infrastructure.Seeding;

internal static class DemoContent
{
    public static readonly (string Title, string Description)[] TicketTemplates =
    [
        ("Cannot log in to the customer portal", "Since this morning our team gets an 'invalid session' error right after entering valid credentials in the customer portal."),
        ("Password reset email not received", "I requested a password reset three times but the email never arrives. Spam folder checked as well."),
        ("Invoice PDF download fails", "Clicking 'Download PDF' on any invoice shows a blank page. It worked fine last week."),
        ("Two-factor code rejected", "The six digit code from the authenticator app is always rejected, even right after it is generated."),
        ("Dashboard takes too long to load", "The main dashboard needs more than 30 seconds to load for users in our regional office."),
        ("Export to CSV is missing columns", "The CSV export of the orders report no longer includes the 'Region' and 'Sales rep' columns."),
        ("Mobile app crashes on startup", "After the latest update the mobile app closes immediately when opened on several Android devices."),
        ("Webhook deliveries failing", "Our webhook endpoint reports that no events were delivered since yesterday at 18:00."),
        ("Request to add five user seats", "We are onboarding new colleagues next month and need five additional user seats on our plan."),
        ("Billing address needs to be updated", "Our company moved offices. Please update the billing address on our account before the next invoice."),
        ("Data import stuck at 90%", "The product catalogue import has been stuck at 90% for over two hours. The file has about 12,000 rows."),
        ("Email notifications are delayed", "Ticket notification emails arrive with a delay of 30 to 60 minutes."),
        ("API returns 429 too often", "Our integration hits the rate limit even though we send far fewer requests than the documented limit."),
        ("Single sign-on configuration help", "We would like to enable single sign-on with our identity provider and need guidance on the required settings."),
        ("Report totals do not match", "The monthly revenue report shows totals that differ from the sum of the individual rows."),
        ("User cannot see shared projects", "A newly invited user cannot see the projects that were shared with the whole team."),
        ("Calendar sync stopped working", "Appointments created in the app are no longer synchronized to our calendars."),
        ("Feature request: bulk edit", "It would save us a lot of time to be able to edit the status of many records at once."),
        ("Wrong time zone in reports", "All times in the scheduled reports are shown in UTC instead of our configured time zone."),
        ("Attachment upload fails", "Uploading attachments larger than 5 MB fails with a generic error message."),
        ("Account locked after failed logins", "One of our administrators is locked out after several failed login attempts and cannot reset it."),
        ("Search does not find recent records", "Records created during the last hour do not show up in the global search."),
        ("Printing labels shows wrong format", "Shipping labels are printed in A4 format instead of the configured 4x6 label size."),
        ("Question about data retention", "How long is deleted data kept in backups, and can we request permanent deletion?"),
        ("Integration token expired", "The integration with our accounting tool stopped working and shows an expired token message.")
    ];

    public const string FirstResponse = "Thanks for reaching out. I am looking into this now.";

    public static readonly string[] ConversationSteps =
    [
        "Could you share a screenshot of the error and the approximate time it happened?",
        "Customer provided the requested logs by email.",
        "Thanks for the extra details, that helped a lot.",
        "Customer confirmed the issue still happens for two more users.",
        "I was able to reproduce the issue and escalated it to the product team.",
        "Customer asked for an update on the expected resolution time.",
        "This is a known issue and a fix is scheduled for the next release.",
        "Customer confirmed the workaround works for now.",
        "We have applied a configuration change on our side. Could you try again?",
        "A fix has been deployed. Please confirm whether everything works as expected."
    ];

    public static readonly string[] ResolutionNotes =
    [
        "Customer confirmed the fix. Resolving the ticket.",
        "Root cause identified and fixed. Marking as resolved.",
        "Request completed. Resolving.",
        "Provided the requested information. Resolving the ticket."
    ];
}
