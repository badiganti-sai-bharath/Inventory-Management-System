using ClosedXML.Excel;
using InventoryManagementSystem.Authorization;
using InventoryManagementSystem.Data;
using InventoryManagementSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace InventoryManagementSystem.Controllers
{
    [PermissionAuthorize("Report.View")]
    public class ReportsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ReportsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ============================================================
        // REPORT INDEX
        // ============================================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string? reportType,
            DateTime? dateFrom,
            DateTime? dateTo,
            int? categoryId,
            string? status,
            string? location,
            int? departmentId)
        {
            var query = _context.Assets
                .Include(a => a.Category)
                .Include(a => a.Organisation)
                .Include(a => a.Department)
                .AsQueryable();

            // Date From
            if (dateFrom.HasValue)
            {
                query = query.Where(a =>
                    a.CreatedDate.Date >= dateFrom.Value.Date);
            }

            // Date To
            if (dateTo.HasValue)
            {
                query = query.Where(a =>
                    a.CreatedDate.Date <= dateTo.Value.Date);
            }

            // Category
            if (categoryId.HasValue && categoryId.Value > 0)
            {
                query = query.Where(a =>
                    a.CategoryId == categoryId.Value);
            }

            // Status
            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(a =>
                    a.Status == status);
            }

            // Location
            if (!string.IsNullOrWhiteSpace(location))
            {
                location = location.Trim();

                query = query.Where(a =>
                    a.Location != null &&
                    a.Location == location);
            }

            // Department
            if (departmentId.HasValue && departmentId.Value > 0)
            {
                query = query.Where(a =>
                    a.DepartmentId == departmentId.Value);
            }

            var assets = await query
                .OrderByDescending(a => a.Id)
                .ToListAsync();

            // ========================================================
            // DROPDOWN DATA
            // ========================================================

            ViewBag.Categories = await _context.Categories
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .ToListAsync();

            ViewBag.Departments = await _context.Departments
                .OrderBy(d => d.Name)
                .ToListAsync();

            ViewBag.Locations = await _context.Assets
                .Where(a =>
                    a.Location != null &&
                    a.Location != "")
                .Select(a => a.Location!)
                .Distinct()
                .OrderBy(x => x)
                .ToListAsync();

            // ========================================================
            // SELECTED FILTER VALUES
            // ========================================================

            ViewBag.ReportType =
                string.IsNullOrWhiteSpace(reportType)
                    ? "Inventory Register"
                    : reportType;

            ViewBag.DateFrom =
                dateFrom?.ToString("yyyy-MM-dd");

            ViewBag.DateTo =
                dateTo?.ToString("yyyy-MM-dd");

            ViewBag.CategoryId = categoryId;
            ViewBag.Status = status;
            ViewBag.Location = location;
            ViewBag.DepartmentId = departmentId;

            // ========================================================
            // SUMMARY COUNTS
            // ========================================================

            ViewBag.TotalAssets = assets.Count;

            ViewBag.AvailableAssets =
                assets.Count(a =>
                    a.Status == "Available");

            ViewBag.AssignedAssets =
                assets.Count(a =>
                    a.Status == "Assigned");

            ViewBag.MaintenanceAssets =
                assets.Count(a =>
                    a.Status == "Under Maintenance");

            ViewBag.DamagedAssets =
                assets.Count(a =>
                    a.Status == "Damaged");

            ViewBag.RetiredAssets =
                assets.Count(a =>
                    a.Status == "Retired");

            ViewBag.LostAssets =
                assets.Count(a =>
                    a.Status == "Lost");

            return View(assets);
        }

        // ============================================================
        // EXPORT TO EXCEL
        // ============================================================

        [HttpGet]
        public async Task<IActionResult> ExportExcel(
            DateTime? dateFrom,
            DateTime? dateTo,
            int? categoryId,
            string? status,
            string? location,
            int? departmentId)
        {
            var assets = await GetFilteredAssets(
                dateFrom,
                dateTo,
                categoryId,
                status,
                location,
                departmentId);

            using var workbook = new XLWorkbook();

            var worksheet =
                workbook.Worksheets.Add("Inventory Report");

            // ========================================================
            // TITLE
            // ========================================================

            worksheet.Cell(1, 1)
                .Value = "AssetNexus - Inventory Report";

            worksheet.Range(1, 1, 1, 10).Merge();

            worksheet.Cell(1, 1)
                .Style.Font.Bold = true;

            worksheet.Cell(1, 1)
                .Style.Font.FontSize = 18;

            worksheet.Cell(1, 1)
                .Style.Alignment.Horizontal =
                    XLAlignmentHorizontalValues.Center;

            // ========================================================
            // GENERATED DATE
            // ========================================================

            worksheet.Cell(2, 1)
                .Value = "Generated Date";

            worksheet.Cell(2, 2)
                .Value = DateTime.Now;

            worksheet.Cell(2, 2)
                .Style.DateFormat.Format =
                    "dd-MM-yyyy HH:mm";

            // ========================================================
            // TOTAL RECORDS
            // ========================================================

            worksheet.Cell(3, 1)
                .Value = "Total Records";

            worksheet.Cell(3, 2)
                .Value = assets.Count;

            // ========================================================
            // HEADERS
            // ========================================================

            int headerRow = 5;

            string[] headers =
            {
                "Asset Code",
                "Asset Name",
                "Category",
                "Status",
                "Location",
                "Department",
                "Serial Number",
                "Purchase Date",
                "Purchase Cost",
                "Created Date"
            };

            for (int i = 0; i < headers.Length; i++)
            {
                worksheet.Cell(headerRow, i + 1)
                    .Value = headers[i];
            }

            var headerRange =
                worksheet.Range(
                    headerRow,
                    1,
                    headerRow,
                    headers.Length);

            headerRange.Style.Font.Bold = true;

            headerRange.Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Center;

            headerRange.Style.Alignment.Vertical =
                XLAlignmentVerticalValues.Center;

            // ========================================================
            // DATA
            // ========================================================

            int row = headerRow + 1;

            foreach (var asset in assets)
            {
                // Asset Code
                worksheet.Cell(row, 1)
                    .Value = asset.AssetCode;

                // Asset Name
                worksheet.Cell(row, 2)
                    .Value = asset.Name;

                // Category
                worksheet.Cell(row, 3)
                    .Value =
                        asset.Category?.Name ?? "N/A";

                // Status
                worksheet.Cell(row, 4)
                    .Value = asset.Status;

                // Location
                worksheet.Cell(row, 5)
                    .Value =
                        asset.Location ?? "N/A";

                // Department
                worksheet.Cell(row, 6)
                    .Value =
                        asset.Department?.Name ?? "N/A";

                // Serial Number
                worksheet.Cell(row, 7)
                    .Value =
                        asset.SerialNumber ?? "N/A";

                // Purchase Date
                if (asset.PurchaseDate.HasValue)
                {
                    worksheet.Cell(row, 8)
                        .Value = asset.PurchaseDate.Value;

                    worksheet.Cell(row, 8)
                        .Style.DateFormat.Format =
                            "dd-MM-yyyy";
                }
                else
                {
                    worksheet.Cell(row, 8)
                        .Value = "N/A";
                }

                // Purchase Cost
                if (asset.PurchaseCost.HasValue)
                {
                    worksheet.Cell(row, 9)
                        .Value =
                            asset.PurchaseCost.Value;

                    worksheet.Cell(row, 9)
                        .Style.NumberFormat.Format =
                            "₹ #,##0.00";
                }
                else
                {
                    worksheet.Cell(row, 9)
                        .Value = "N/A";
                }

                // Created Date
                worksheet.Cell(row, 10)
                    .Value = asset.CreatedDate;

                worksheet.Cell(row, 10)
                    .Style.DateFormat.Format =
                        "dd-MM-yyyy HH:mm";

                row++;
            }

            // ========================================================
            // CREATE EXCEL TABLE
            // ========================================================

            if (assets.Count > 0)
            {
                var tableRange =
                    worksheet.Range(
                        headerRow,
                        1,
                        row - 1,
                        headers.Length);

                tableRange.CreateTable(
                    "InventoryTable");
            }

            // ========================================================
            // EXCEL FORMATTING
            // ========================================================

            worksheet.Columns()
                .AdjustToContents();

            worksheet.SheetView
                .FreezeRows(headerRow);

            // ========================================================
            // RETURN FILE
            // ========================================================

            using var stream = new MemoryStream();

            workbook.SaveAs(stream);

            stream.Position = 0;

            string fileName =
                $"AssetNexus_Inventory_Report_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

            return File(
                stream.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName);
        }

        // ============================================================
        // EXPORT TO PDF
        // ============================================================

        [HttpGet]
        public async Task<IActionResult> ExportPdf(
            DateTime? dateFrom,
            DateTime? dateTo,
            int? categoryId,
            string? status,
            string? location,
            int? departmentId)
        {
            var assets = await GetFilteredAssets(
                dateFrom,
                dateTo,
                categoryId,
                status,
                location,
                departmentId);

            // QuestPDF community license
            QuestPDF.Settings.License =
                LicenseType.Community;

            // ========================================================
            // CREATE PDF
            // ========================================================

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    // ------------------------------------------------
                    // PAGE SETTINGS
                    // ------------------------------------------------

                    page.Size(
                        PageSizes.A4.Landscape());

                    page.Margin(30);

                    page.DefaultTextStyle(
                        x => x.FontSize(9));

                    // ------------------------------------------------
                    // HEADER
                    // ------------------------------------------------

                    page.Header()
                        .Column(column =>
                        {
                            column.Item()
                                .Text("AssetNexus")
                                .FontSize(22)
                                .Bold();

                            column.Item()
                                .Text(
                                    "Organisational Asset Management System")
                                .FontSize(11);

                            column.Item()
                                .PaddingTop(8)
                                .Text("Inventory Report")
                                .FontSize(16)
                                .Bold();

                            column.Item()
                                .Text(
                                    $"Generated: {DateTime.Now:dd-MM-yyyy HH:mm}");

                            column.Item()
                                .Text(
                                    $"Total Records: {assets.Count}");
                        });

                    // ------------------------------------------------
                    // CONTENT
                    // ------------------------------------------------

                    page.Content()
                        .PaddingTop(15)
                        .Column(column =>
                        {
                            column.Item()
                                .Text(
                                    $"Report Records: {assets.Count}")
                                .Bold();

                            column.Item()
                                .PaddingTop(10)
                                .Table(table =>
                                {
                                    // --------------------------------
                                    // TABLE COLUMNS
                                    // --------------------------------

                                    table.ColumnsDefinition(
                                        columns =>
                                        {
                                            columns.RelativeColumn();

                                            columns.RelativeColumn(1.4f);

                                            columns.RelativeColumn();

                                            columns.RelativeColumn();

                                            columns.RelativeColumn();

                                            columns.RelativeColumn();

                                            columns.RelativeColumn();

                                            columns.RelativeColumn();
                                        });

                                    // --------------------------------
                                    // TABLE HEADER
                                    // --------------------------------

                                    table.Header(header =>
                                    {
                                        header.Cell()
                                            .Element(HeaderCell)
                                            .Text("Asset Code");

                                        header.Cell()
                                            .Element(HeaderCell)
                                            .Text("Asset Name");

                                        header.Cell()
                                            .Element(HeaderCell)
                                            .Text("Category");

                                        header.Cell()
                                            .Element(HeaderCell)
                                            .Text("Status");

                                        header.Cell()
                                            .Element(HeaderCell)
                                            .Text("Location");

                                        header.Cell()
                                            .Element(HeaderCell)
                                            .Text("Department");

                                        header.Cell()
                                            .Element(HeaderCell)
                                            .Text("Purchase Date");

                                        header.Cell()
                                            .Element(HeaderCell)
                                            .Text("Purchase Cost");
                                    });

                                    // --------------------------------
                                    // TABLE DATA
                                    // --------------------------------

                                    foreach (var asset in assets)
                                    {
                                        table.Cell()
                                            .Element(DataCell)
                                            .Text(
                                                asset.AssetCode ?? "");

                                        table.Cell()
                                            .Element(DataCell)
                                            .Text(
                                                asset.Name ?? "");

                                        table.Cell()
                                            .Element(DataCell)
                                            .Text(
                                                asset.Category?.Name
                                                ?? "N/A");

                                        table.Cell()
                                            .Element(DataCell)
                                            .Text(
                                                asset.Status
                                                ?? "N/A");

                                        table.Cell()
                                            .Element(DataCell)
                                            .Text(
                                                asset.Location
                                                ?? "N/A");

                                        table.Cell()
                                            .Element(DataCell)
                                            .Text(
                                                asset.Department?.Name
                                                ?? "N/A");

                                        // ----------------------------
                                        // NULLABLE PURCHASE DATE
                                        // ----------------------------

                                        table.Cell()
                                            .Element(DataCell)
                                            .Text(
                                                asset.PurchaseDate.HasValue
                                                    ? asset.PurchaseDate.Value
                                                        .ToString("dd-MM-yyyy")
                                                    : "N/A");

                                        // ----------------------------
                                        // NULLABLE PURCHASE COST
                                        // ----------------------------

                                        table.Cell()
                                            .Element(DataCell)
                                            .Text(
                                                asset.PurchaseCost.HasValue
                                                    ? "₹ " +
                                                      asset.PurchaseCost.Value
                                                        .ToString("N2")
                                                    : "N/A");
                                    }
                                });
                        });

                    // ------------------------------------------------
                    // FOOTER
                    // ------------------------------------------------
                    // Do NOT use page.Context here.
                    // It is not supported by the installed QuestPDF
                    // version.
                    // ------------------------------------------------

                    page.Footer()
                        .AlignCenter()
                        .Text(
                            "AssetNexus | Organisational Asset Management System");
                });
            });

            // ========================================================
            // GENERATE PDF
            // ========================================================

            byte[] pdfBytes =
                document.GeneratePdf();

            string fileName =
                $"AssetNexus_Inventory_Report_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";

            return File(
                pdfBytes,
                "application/pdf",
                fileName);
        }

        // ============================================================
        // GET FILTERED ASSETS
        // ============================================================

        private async Task<List<Asset>> GetFilteredAssets(
            DateTime? dateFrom,
            DateTime? dateTo,
            int? categoryId,
            string? status,
            string? location,
            int? departmentId)
        {
            var query = _context.Assets
                .Include(a => a.Category)
                .Include(a => a.Organisation)
                .Include(a => a.Department)
                .AsQueryable();

            // --------------------------------------------------------
            // DATE FROM
            // --------------------------------------------------------

            if (dateFrom.HasValue)
            {
                query = query.Where(a =>
                    a.CreatedDate.Date >=
                    dateFrom.Value.Date);
            }

            // --------------------------------------------------------
            // DATE TO
            // --------------------------------------------------------

            if (dateTo.HasValue)
            {
                query = query.Where(a =>
                    a.CreatedDate.Date <=
                    dateTo.Value.Date);
            }

            // --------------------------------------------------------
            // CATEGORY
            // --------------------------------------------------------

            if (categoryId.HasValue &&
                categoryId.Value > 0)
            {
                query = query.Where(a =>
                    a.CategoryId ==
                    categoryId.Value);
            }

            // --------------------------------------------------------
            // STATUS
            // --------------------------------------------------------

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(a =>
                    a.Status == status);
            }

            // --------------------------------------------------------
            // LOCATION
            // --------------------------------------------------------

            if (!string.IsNullOrWhiteSpace(location))
            {
                location = location.Trim();

                query = query.Where(a =>
                    a.Location != null &&
                    a.Location == location);
            }

            // --------------------------------------------------------
            // DEPARTMENT
            // --------------------------------------------------------

            if (departmentId.HasValue &&
                departmentId.Value > 0)
            {
                query = query.Where(a =>
                    a.DepartmentId ==
                    departmentId.Value);
            }

            // --------------------------------------------------------
            // RETURN
            // --------------------------------------------------------

            return await query
                .OrderByDescending(a => a.Id)
                .ToListAsync();
        }

        // ============================================================
        // PDF HEADER CELL
        // ============================================================

        private static IContainer HeaderCell(
            IContainer container)
        {
            return container
                .Background("#E9ECEF")
                .Border(1)
                .BorderColor("#CCCCCC")
                .Padding(5)
                .DefaultTextStyle(
                    x => x.Bold());
        }

        // ============================================================
        // PDF DATA CELL
        // ============================================================

        private static IContainer DataCell(
            IContainer container)
        {
            return container
                .Border(1)
                .BorderColor("#DDDDDD")
                .Padding(4);
        }
    }
}