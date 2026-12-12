
using System.Security.Claims;
using EWallet.Data.Repositories;
using EWallet.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EWallet.Controllers;

[Authorize(Roles = "Client")]
public class WalletController : Controller
{
    private readonly AccountRepository _accountRepository;
    private readonly TransactionRepository _transactionRepository;

    public WalletController(
        AccountRepository accountRepository,
        TransactionRepository transactionRepository)
    {
        _accountRepository = accountRepository;
        _transactionRepository = transactionRepository;
    }

    public async Task<IActionResult> Index()
    {
        // Get the authenticated user ID
        var userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(userIdValue, out int userId))
            return Forbid();

        // Get the client's wallet
        var account = await _accountRepository.GetByUserIdAsync(userId);

        // Return an empty wallet if the client has no account
        if (account == null)
        {
            return View(new WalletViewModel
            {
                HasAccount = false
            });
        }

        // Get transaction data for this account
        var recentTransactions =
            await _transactionRepository.GetRecentByAccountIdAsync(account.IdAccount);

        var monthlySummary =
            await _transactionRepository.GetMonthlySummaryAsync(account.IdAccount);

        var categoryExpenses =
            await _transactionRepository.GetCategoryExpensesAsync(account.IdAccount);

        // Build the wallet dashboard ViewModel
        var model = new WalletViewModel
        {
            HasAccount = true,
            NumeroCompte = account.NumeroCompte,
            Solde = account.Solde,
            Devise = account.Devise,
            Statut = account.Statut,
            DateCreation = account.DateCreation,
            RecentTransactions = recentTransactions,
            MonthlySummary = monthlySummary,
            CategoryExpenses = categoryExpenses
        };

        return View(model);
    }
}
