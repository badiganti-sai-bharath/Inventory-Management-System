using InventoryManagementSystem.Authorization;
using InventoryManagementSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;

namespace InventoryManagementSystem.Controllers
{
    public class AuditLogsController : Controller
    {
        private readonly IWebHostEnvironment _environment;

        public AuditLogsController(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        // ============================================================
        // AUDIT TRAIL
        // ============================================================

        [HttpGet]
        [PermissionAuthorize("Report.View")]
        public IActionResult Index(
            string? search = null,
            string? actionFilter = null)
        {
            var logs = new List<AuditLog>();

            // --------------------------------------------------------
            // DATABASE PATH
            // --------------------------------------------------------

            string databasePath = Path.Combine(
                _environment.ContentRootPath,
                "assetnexus.db"
            );

            try
            {
                // ----------------------------------------------------
                // OPEN SQLITE DATABASE
                // ----------------------------------------------------

                using var connection = new SqliteConnection(
                    $"Data Source={databasePath}"
                );

                connection.Open();

                // ----------------------------------------------------
                // READ AUDIT LOGS
                // ----------------------------------------------------

                using var command = connection.CreateCommand();

                command.CommandText = @"
                    SELECT
                        Id,
                        Action,
                        EntityName,
                        EntityId,
                        UserId,
                        Description,
                        CreatedDate
                    FROM AuditLogs
                    ORDER BY Id DESC;
                ";

                using var reader = command.ExecuteReader();

                // ----------------------------------------------------
                // LOAD AUDIT RECORDS
                // ----------------------------------------------------

                while (reader.Read())
                {
                    var log = new AuditLog();

                    // ID
                    if (reader["Id"] != DBNull.Value)
                    {
                        log.Id = Convert.ToInt32(
                            reader["Id"]);
                    }

                    // ACTION
                    log.Action =
                        reader["Action"] == DBNull.Value
                        ? string.Empty
                        : reader["Action"]?.ToString()
                          ?? string.Empty;

                    // ENTITY NAME
                    log.EntityName =
                        reader["EntityName"] == DBNull.Value
                        ? string.Empty
                        : reader["EntityName"]?.ToString()
                          ?? string.Empty;

                    // ENTITY ID
                    if (reader["EntityId"] != DBNull.Value)
                    {
                        log.EntityId =
                            Convert.ToInt32(
                                reader["EntityId"]);
                    }

                    // USER ID
                    if (reader["UserId"] != DBNull.Value)
                    {
                        log.UserId =
                            Convert.ToInt32(
                                reader["UserId"]);
                    }

                    // DESCRIPTION
                    log.Description =
                        reader["Description"] == DBNull.Value
                        ? string.Empty
                        : reader["Description"]?.ToString()
                          ?? string.Empty;

                    // CREATED DATE
                    if (reader["CreatedDate"] != DBNull.Value)
                    {
                        string dateText =
                            reader["CreatedDate"]?.ToString()
                            ?? string.Empty;

                        if (DateTime.TryParse(
                            dateText,
                            out DateTime parsedDate))
                        {
                            log.CreatedDate = parsedDate;
                        }
                        else
                        {
                            log.CreatedDate = DateTime.Now;
                        }
                    }
                    else
                    {
                        log.CreatedDate = DateTime.Now;
                    }

                    logs.Add(log);
                }

                reader.Close();
                connection.Close();

                // ----------------------------------------------------
                // SEARCH FILTER
                // ----------------------------------------------------

                if (!string.IsNullOrWhiteSpace(search))
                {
                    search = search.Trim();

                    logs = logs
                        .Where(log =>
                            (
                                !string.IsNullOrEmpty(log.Action)
                                &&
                                log.Action.Contains(
                                    search,
                                    StringComparison.OrdinalIgnoreCase)
                            )
                            ||
                            (
                                !string.IsNullOrEmpty(log.EntityName)
                                &&
                                log.EntityName.Contains(
                                    search,
                                    StringComparison.OrdinalIgnoreCase)
                            )
                            ||
                            (
                                !string.IsNullOrEmpty(log.Description)
                                &&
                                log.Description.Contains(
                                    search,
                                    StringComparison.OrdinalIgnoreCase)
                            )
                        )
                        .ToList();
                }

                // ----------------------------------------------------
                // ACTION FILTER
                //
                // IMPORTANT:
                // Use actionFilter instead of action.
                // "action" is an MVC route value and can contain
                // the controller action name "Index".
                // ----------------------------------------------------

                if (!string.IsNullOrWhiteSpace(actionFilter))
                {
                    actionFilter = actionFilter.Trim();

                    logs = logs
                        .Where(log =>
                            string.Equals(
                                log.Action,
                                actionFilter,
                                StringComparison.OrdinalIgnoreCase))
                        .ToList();
                }

                // ----------------------------------------------------
                // RETURN AUDIT LOGS TO VIEW
                // ----------------------------------------------------

                return View(logs);
            }
            catch
            {
                // ----------------------------------------------------
                // RETURN EMPTY LIST IF DATABASE READ FAILS
                // ----------------------------------------------------

                return View(logs);
            }
        }
    }
}