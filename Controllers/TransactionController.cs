
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using EWallet.Data.Repositories;
using EWallet.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;

namespace EWallet.Controllers;

[Authorize(Roles = "Client")]
public class TransactionController : Controller
{
    private readonly AccountRepository _accountRepository;
    private readonly TransactionRepository _transactionRepository;
    private readonly CategoryRepository _categoryRepository;
    private readonly ITimeLimitedDataProtector _protector;

    public TransactionController(
        AccountRepository accountRepository,
        TransactionRepository transactionRepository,
        CategoryRepository categoryRepository,
        IDataProtectionProvider dataProtectionProvider)
    {
        _accountRepository = accountRepository;
        _transactionRepository = transactionRepository;
        _categoryRepository = categoryRepository;
        _protector = dataProtectionProvider
            .CreateProtector("EWallet.TransferConfirmation")
            .ToTimeLimitedDataProtector();
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new TransferViewModel();
        model.Categories = await _categoryRepository.GetAllAsync();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyRecipient(string accountNumber)
    {
        if (!int.TryParse(
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out int userId))
            return Forbid();

        var account = await _accountRepository.GetByUserIdAsync(userId);

        if (account == null || account.Statut != "Active")
            return BadRequest(new { message = "This account is not active." });

        if (string.IsNullOrWhiteSpace(accountNumber))
            return BadRequest(new { message = "Enter a recipient account number." });

        var recipientName = await _accountRepository.GetRecipientNameAsync(
            accountNumber, account.IdAccount);

        if (recipientName == null)
            return BadRequest(new { message = "Invalid or inactive recipient account." });

        return Json(new { recipientName });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TransferViewModel model)
    {
        model.Categories = await _categoryRepository.GetAllAsync();

        if (!ModelState.IsValid)
            return View(model);

        if (!int.TryParse(
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out int userId))
            return Forbid();

        var account = await _accountRepository.GetByUserIdAsync(userId);

        if (account == null || account.Statut != "Active")
        {
            ModelState.AddModelError("", "This account is not active.");
            return View(model);
        }

        model.NumeroCompteDestinataire =
            model.NumeroCompteDestinataire.Trim();

        model.RecipientName = await _accountRepository.GetRecipientNameAsync(
            model.NumeroCompteDestinataire, account.IdAccount);

        if (model.RecipientName == null)
            ModelState.AddModelError(
                nameof(model.NumeroCompteDestinataire),
                "Invalid or inactive recipient account.");

        if (decimal.Round(model.Montant, 2) != model.Montant)
            ModelState.AddModelError(
                nameof(model.Montant),
                "Use a maximum of two decimal places.");

        if (account.Solde < model.Montant)
            ModelState.AddModelError(
                nameof(model.Montant), "Insufficient balance.");

        if (!model.Categories.Any(c => c.IdCategorie == model.IdCategorie))
            ModelState.AddModelError(
                nameof(model.IdCategorie), "Please select a valid category.");

        if (!ModelState.IsValid)
            return View(model);

        model.Currency = account.Devise;

        var confirmation = new TransferConfirmation(
            userId,
            account.IdAccount,
            model.NumeroCompteDestinataire,
            model.RecipientName!,
            model.IdCategorie,
            model.Montant,
            model.Description,
            "TX" + Guid.NewGuid().ToString("N")[..16].ToUpperInvariant());

        ViewData["ConfirmationToken"] = _protector.Protect(
            JsonSerializer.Serialize(confirmation),
            TimeSpan.FromMinutes(10));

        return View("Review", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(string token)
    {
        if (!int.TryParse(
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out int userId))
            return Forbid();

        TransferConfirmation? confirmation;

        try
        {
            confirmation = JsonSerializer.Deserialize<TransferConfirmation>(
                _protector.Unprotect(token ?? string.Empty));
        }
        catch (CryptographicException)
        {
            TempData["TransferError"] =
                "Your confirmation is invalid or has expired.";
            return RedirectToAction(nameof(Create));
        }
        catch (JsonException)
        {
            return BadRequest();
        }

        if (confirmation == null || confirmation.UserId != userId)
            return Forbid();

        var account = await _accountRepository.GetByUserIdAsync(userId);

        if (account == null ||
            account.IdAccount != confirmation.SenderId ||
            account.Statut != "Active")
            return Forbid();

        var recipientName = await _accountRepository.GetRecipientNameAsync(
            confirmation.RecipientNumber, account.IdAccount);

        if (recipientName == null ||
            recipientName != confirmation.RecipientName)
        {
            TempData["TransferError"] =
                "Recipient details have changed. Please review your transfer again.";
            return RedirectToAction(nameof(Create));
        }

        var categories = await _categoryRepository.GetAllAsync();

        if (!categories.Any(c => c.IdCategorie == confirmation.CategoryId))
        {
            TempData["TransferError"] = "The selected category is no longer available.";
            return RedirectToAction(nameof(Create));
        }

        string? error = await _transactionRepository.CreateTransferAsync(
            account.IdAccount,
            confirmation.RecipientNumber,
            confirmation.CategoryId,
            confirmation.Amount,
            confirmation.Description,
            confirmation.Reference);

        if (error != null)
        {
            TempData["TransferError"] = error;
            return RedirectToAction(nameof(Create));
        }

        TempData["TransferSuccess"] = "Your transfer was completed successfully.";
        TempData["TransferReference"] = confirmation.Reference;

        return RedirectToAction("Index", "Wallet");
    }

    private sealed record TransferConfirmation(
        int UserId,
        int SenderId,
        string RecipientNumber,
        string RecipientName,
        int CategoryId,
        decimal Amount,
        string? Description,
        string Reference);
}
