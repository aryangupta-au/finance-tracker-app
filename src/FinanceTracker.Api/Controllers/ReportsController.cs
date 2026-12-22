using System.Text;
using FinanceTracker.Application.Reporting;
using FinanceTracker.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace FinanceTracker.Api.Controllers;

[ApiController]
[Route("api/reports")]
public sealed class ReportsController : ControllerBase
{
    private readonly ReportService _reports;
    private readonly CsvExportService _csvExport;

    public ReportsController(ReportService reports, CsvExportService csvExport)
    {
        _reports = reports;
        _csvExport = csvExport;
    }

    /// <summary>
    /// Monthly report. Defaults to the current month when year/month
    /// are not supplied.
    /// </summary>
    [HttpGet("monthly")]
    public async Task<ActionResult<MonthlyReport>> Monthly(
        [FromQuery] int? year,
        [FromQuery] int? month,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        return Ok(await _reports.MonthlyAsync(
            year ?? now.Year, month ?? now.Month, cancellationToken));
    }

    /// <summary>Downloads transactions as a CSV file (AUD amounts).</summary>
    [HttpGet("transactions.csv")]
    public async Task<IActionResult> TransactionsCsv(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        CancellationToken cancellationToken)
    {
        var csv = await _csvExport.ExportTransactionsAsync(from, to, cancellationToken);
        var bytes = Encoding.UTF8.GetBytes(csv);
        return File(bytes, "text/csv", "transactions.csv");
    }
}
