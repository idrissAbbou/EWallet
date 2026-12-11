
using System.Text.Json;
using EWallet.Data.Repositories;
using EWallet.Services;
using EWallet.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EWallet.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly AccountRepository _accountRepository;
    private readonly TransactionRepository _transactionRepository;
    private readonly PythonAgentClient _pythonAgentClient;
    private readonly ILogger<AdminController> _logger;

    public AdminController(
        AccountRepository accountRepository,
        TransactionRepository transactionRepository,
        PythonAgentClient pythonAgentClient,
        ILogger<AdminController> logger)
    {
        _accountRepository = accountRepository;
        _transactionRepository = transactionRepository;
        _pythonAgentClient = pythonAgentClient;
        _logger = logger;
    }

    public IActionResult Index()
    {
        return Content($"Welcome Admin: {User.Identity?.Name}");
    }

    public async Task<IActionResult> Accounts(
        int page = 1,
        string search = "",
        string sort = "")
    {
        const int pageSize = 10;

        page = Math.Max(1, page);
        search = search?.Trim() ?? "";

        int totalAccounts = await _accountRepository.GetTotalCountAsync(search);

        int totalPages = (int)Math.Ceiling(
            totalAccounts / (double)pageSize);

        if (totalPages > 0 && page > totalPages)
            page = totalPages;

        var accounts = await _accountRepository.GetAllAsync(
            page, pageSize, search, sort);

        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalAccounts = totalAccounts;
        ViewBag.Search = search;
        ViewBag.Sort = sort;

        return View(accounts);
    }

    public async Task<IActionResult> Transactions(int page = 1)
    {
        const int pageSize = 20;

        page = Math.Max(1, page);
        int totalTransactions =
            await _transactionRepository.GetTotalTransactionCountAsync();
        int totalPages = (int)Math.Ceiling(
            totalTransactions / (double)pageSize);

        if (totalPages > 0 && page > totalPages)
            page = totalPages;

        var transactions = await _transactionRepository.GetAllForAdminAsync(
            page, pageSize);

        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalTransactions = totalTransactions;

        return View(transactions);
    }

    public async Task<IActionResult> TransactionDetails(int id)
    {
        var transaction =
            await _transactionRepository.GetDetailsForAdminAsync(id);

        if (transaction is null)
            return NotFound();

        if (!string.IsNullOrWhiteSpace(
                transaction.LatestReport?.ShapExplanationJson))
        {
            try
            {
                transaction.FeatureExplanation =
                    JsonSerializer.Deserialize<FraudShapExplanationViewModel>(
                        transaction.LatestReport.ShapExplanationJson);
                transaction.FeatureExplanationInvalid =
                    transaction.FeatureExplanation is null;
            }
            catch (JsonException exception)
            {
                transaction.FeatureExplanationInvalid = true;
                _logger.LogWarning(
                    exception,
                    "Could not parse SHAP explanation for transaction {TransactionId}",
                    id);
            }
        }

        return View(transaction);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AnalyzeTransaction(
        int id,
        CancellationToken cancellationToken)
    {
        var request = await _transactionRepository.GetForAnalysisAsync(id);
        if (request is null)
            return NotFound();

        if (!request.HasBalanceSnapshots)
        {
            TempData["Error"] =
                "This transaction has no balance snapshots and cannot be analyzed.";
            return RedirectToAction(nameof(TransactionDetails), new { id });
        }

        try
        {
            var result = await _pythonAgentClient.AnalyzeAsync(
                request, cancellationToken);

            if (result is null || !result.Success ||
                result.TransactionId != id ||
                string.IsNullOrWhiteSpace(result.Report))
            {
                TempData["Error"] =
                    "The fraud agent did not return a complete analysis.";
                return RedirectToAction(nameof(TransactionDetails), new { id });
            }

            TempData["Success"] =
                "Fraud analysis completed and the report was saved.";
        }
        catch (HttpRequestException exception)
        {
            _logger.LogError(
                exception,
                "Fraud analysis request failed for transaction {TransactionId}",
                id);
            TempData["Error"] =
                "Could not communicate with the fraud agent. Confirm it is running and try again.";
        }
        catch (JsonException exception)
        {
            _logger.LogError(
                exception,
                "Fraud agent returned an invalid response for transaction {TransactionId}",
                id);
            TempData["Error"] =
                "The fraud agent returned an invalid response. Try again later.";
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(
                "Fraud analysis timed out for transaction {TransactionId}",
                id);
            TempData["Error"] =
                "The fraud agent did not respond in time. Try again later.";
        }

        return RedirectToAction(nameof(TransactionDetails), new { id });
    }

    public async Task<IActionResult> Details(int id)
    {
        var account = await _accountRepository.GetAccountDetailsAsync(id);

        if (account == null)
        {
            return NotFound();
        }

        return View(account);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, string newStatus)
    {
        if (newStatus != "Active" && newStatus != "Blocked")
        {
            return BadRequest();
        }

        bool updated = await _accountRepository.UpdateStatusAsync(id, newStatus);

        if (!updated)
        {
            return NotFound();
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SoftDelete(int id)
    {
        bool deleted = await _accountRepository.SoftDeleteAsync(id);

        if (!deleted)
        {
            TempData["Error"] =
                "Account cannot be deleted. Check that the balance is zero and the account is not already closed or deleted.";

            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["Success"] = "Account deleted successfully.";

        return RedirectToAction(nameof(Accounts));
    }
}
