using InventoryManagementSystem.Data;
using InventoryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagementSystem.Data.Services
{
    public class NotificationService
    {
        private readonly ApplicationDbContext _context;
        private readonly EmailService _emailService;
        private readonly ILogger<NotificationService> _logger;

        public NotificationService(
            ApplicationDbContext context,
            EmailService emailService,
            ILogger<NotificationService> logger)
        {
            _context = context;
            _emailService = emailService;
            _logger = logger;
        }

        public async Task NotifyAssetChangeAsync(
            string action,
            int assetId,
            string assetName,
            string assetCode,
            int performedByUserId)
        {
            try
            {
                // =====================================================
                // GET USER WHO PERFORMED THE ACTION
                // =====================================================

                var performedByUser = await _context.Users
                    .Include(u => u.Role)
                    .FirstOrDefaultAsync(
                        u => u.Id == performedByUserId);

                string performedByName =
                    performedByUser == null
                        ? "System User"
                        : $"{performedByUser.FirstName} {performedByUser.LastName}";


                // =====================================================
                // CREATE NOTIFICATION DETAILS
                // =====================================================

                string title;
                string message;
                string notificationType;
                string emailSubject;

                switch (action)
                {
                    case "Created":

                        title = "Asset Created";

                        message =
                            $"New Asset Added: {assetName} ({assetCode}) " +
                            $"was added by {performedByName}.";

                        notificationType = "Asset Created";

                        emailSubject =
                            $"Asset Created - {assetCode}";

                        break;


                    case "Updated":

                        title = "Asset Updated";

                        message =
                            $"Asset Updated: {assetName} ({assetCode}) " +
                            $"was updated by {performedByName}.";

                        notificationType = "Asset Updated";

                        emailSubject =
                            $"Asset Updated - {assetCode}";

                        break;


                    case "Deleted":

                        title = "Asset Deleted";

                        message =
                            $"Asset Deleted: {assetName} ({assetCode}) " +
                            $"was deleted by {performedByName}.";

                        notificationType = "Asset Deleted";

                        emailSubject =
                            $"Asset Deleted - {assetCode}";

                        break;


                    default:

                        title = "Asset Activity";

                        message =
                            $"Asset {assetName} ({assetCode}) " +
                            $"was changed by {performedByName}.";

                        notificationType = "Asset Activity";

                        emailSubject =
                            $"Asset Activity - {assetCode}";

                        break;
                }


                // =====================================================
                // FIND ASSET MANAGERS
                // =====================================================

                var assetManagers = await _context.Users
                    .Include(u => u.Role)
                    .Where(u =>
                        u.IsActive &&
                        u.Role != null &&
                        u.Role.Name == "Asset Manager")
                    .ToListAsync();


                // =====================================================
                // FIND INVENTORY EXECUTIVES
                // =====================================================

                var inventoryExecutives = await _context.Users
                    .Include(u => u.Role)
                    .Where(u =>
                        u.IsActive &&
                        u.Role != null &&
                        u.Role.Name == "Inventory Executive")
                    .ToListAsync();


                // =====================================================
                // COMBINE RECIPIENTS
                // REMOVE DUPLICATES
                // =====================================================

                var recipients = assetManagers
                    .Concat(inventoryExecutives)
                    .GroupBy(u => u.Id)
                    .Select(g => g.First())
                    .ToList();


                // =====================================================
                // CREATE IN-APP NOTIFICATION FOR EACH RECIPIENT
                // =====================================================

                foreach (var user in recipients)
                {
                    _context.Notifications.Add(
                        new Notification
                        {
                            UserId = user.Id,

                            // Existing database requires Title
                            Title = title,

                            Message = message,

                            NotificationType =
                                notificationType,

                            EntityId = assetId,

                            IsRead = false,

                            CreatedDate =
                                DateTime.Now
                        });
                }


                // =====================================================
                // SAVE IN-APP NOTIFICATIONS
                // =====================================================

                await _context.SaveChangesAsync();


                // =====================================================
                // CREATE EMAIL BODY
                // =====================================================

                string htmlBody = $@"
<!DOCTYPE html>
<html>
<head>

    <meta charset='UTF-8'>

    <style>

        body {{
            margin: 0;
            padding: 0;
            background-color: #f4f6f8;
            font-family: Arial, Helvetica, sans-serif;
        }}

        .container {{
            max-width: 650px;
            margin: 30px auto;
            background-color: #ffffff;
            border-radius: 10px;
            overflow: hidden;
            box-shadow: 0 2px 10px rgba(0,0,0,0.08);
        }}

        .header {{
            background-color: #1f2937;
            color: #ffffff;
            padding: 25px;
            text-align: center;
        }}

        .header h1 {{
            margin: 0;
            font-size: 28px;
        }}

        .header p {{
            margin: 8px 0 0;
            font-size: 14px;
        }}

        .content {{
            padding: 30px;
            color: #374151;
        }}

        .content h2 {{
            margin-top: 0;
            color: #111827;
        }}

        .details {{
            width: 100%;
            border-collapse: collapse;
            margin-top: 20px;
        }}

        .details td {{
            padding: 12px;
            border-bottom: 1px solid #e5e7eb;
        }}

        .label {{
            font-weight: bold;
            width: 35%;
        }}

        .message {{
            margin-top: 20px;
            padding: 15px;
            background-color: #f9fafb;
            border-radius: 6px;
        }}

        .footer {{
            background-color: #f9fafb;
            padding: 20px;
            text-align: center;
            color: #6b7280;
            font-size: 13px;
        }}

    </style>

</head>

<body>

    <div class='container'>

        <div class='header'>

            <h1>AssetNexus</h1>

            <p>
                Organisational Asset Management System
            </p>

        </div>


        <div class='content'>

            <h2>{title}</h2>

            <p>
                Hello,
            </p>

            <p>
                This is an automated notification from
                <strong>AssetNexus</strong>.
            </p>


            <div class='message'>

                <strong>
                    {message}
                </strong>

            </div>


            <table class='details'>

                <tr>

                    <td class='label'>
                        Asset Name
                    </td>

                    <td>
                        {assetName}
                    </td>

                </tr>


                <tr>

                    <td class='label'>
                        Asset Code
                    </td>

                    <td>
                        {assetCode}
                    </td>

                </tr>


                <tr>

                    <td class='label'>
                        Action
                    </td>

                    <td>
                        {action}
                    </td>

                </tr>


                <tr>

                    <td class='label'>
                        Performed By
                    </td>

                    <td>
                        {performedByName}
                    </td>

                </tr>


                <tr>

                    <td class='label'>
                        Date & Time
                    </td>

                    <td>
                        {DateTime.Now:dd-MM-yyyy HH:mm:ss}
                    </td>

                </tr>

            </table>


            <p style='margin-top:25px;'>

                Please log in to AssetNexus
                to view the latest asset information.

            </p>

        </div>


        <div class='footer'>

            <p>
                AssetNexus — One Nexus for Every Organisational Asset.
            </p>

            <p>
                This is an automated email.
                Please do not reply.
            </p>

        </div>

    </div>

</body>
</html>
";


                // =====================================================
                // SEND EMAIL TO ALL RECIPIENTS
                // =====================================================

                foreach (var user in recipients)
                {
                    if (string.IsNullOrWhiteSpace(user.Email))
                    {
                        _logger.LogWarning(
                            "Email notification skipped for UserId {UserId} " +
                            "because the user has no email address.",
                            user.Id);

                        continue;
                    }


                    try
                    {
                        await _emailService.SendEmailAsync(
                            user.Email,
                            emailSubject,
                            htmlBody);

                        _logger.LogInformation(
                            "Asset email notification sent to {Email}. " +
                            "Action: {Action}, AssetCode: {AssetCode}",
                            user.Email,
                            action,
                            assetCode);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(
                            ex,
                            "Failed to send asset email notification " +
                            "to {Email}. Action: {Action}, " +
                            "AssetCode: {AssetCode}",
                            user.Email,
                            action,
                            assetCode);

                        // Do not stop the remaining recipients
                        // if one email fails.
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to create/process asset notification. " +
                    "Action: {Action}, AssetId: {AssetId}",
                    action,
                    assetId);
            }
        }
    }
}