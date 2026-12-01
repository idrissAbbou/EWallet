using System.Security.Claims;
using EWallet.Data.Repositories;
using EWallet.Models;
using EWallet.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace EWallet.Controllers;

[Authorize(Roles = "Client")]
public class WalletController : Controller
{
    private readonly AccountRepository _accountRepository;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly TransactionRepository _transactionRepository;

    public WalletController(
        AccountRepository accountRepository,
        UserManager<ApplicationUser> userManager,
        TransactionRepository transactionRepository)
    {
        _accountRepository = accountRepository;
        _userManager = userManager;
        _transactionRepository = transactionRepository;
    }

    public async Task<IActionResult> Index()
    {
        // Get the authenticated user ID
        var userIdValue =
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(userIdValue, out int userId))
            return Forbid();

        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Forbid();

        // Get the client's wallet
        var account = await _accountRepository.GetByUserIdAsync(userId);

        // Return an empty wallet if the client has no account
        if (account == null)
        {
            return View(new WalletViewModel
            {
                HasAccount = false,
                Nom = user.Nom,
                Prenom = user.Prenom,
                Email = user.Email ?? string.Empty,
                UserName = user.UserName ?? string.Empty,
                PhoneNumber = user.PhoneNumber,
                UserDateCreation = user.DateCreation
            });
        }

        // Get transaction data for this account
        var recentTransactions =
            await _transactionRepository.GetRecentByAccountIdAsync(account.IdAccount);

        var monthlySummary =
            await _transactionRepository.GetMonthlySummaryAsync(account.IdAccount);

        // Build the wallet dashboard ViewModel
        var model = new WalletViewModel
        {
            HasAccount = true,
            NumeroCompte = account.NumeroCompte,
            Solde = account.Solde,
            Devise = account.Devise,
            Statut = account.Statut,
            DateCreation = account.DateCreation,
            Nom = user.Nom,
            Prenom = user.Prenom,
            Email = user.Email ?? string.Empty,
            UserName = user.UserName ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            UserDateCreation = user.DateCreation,
            RecentTransactions = recentTransactions,
            MonthlySummary = monthlySummary
        };

        return View(model);
    }
}