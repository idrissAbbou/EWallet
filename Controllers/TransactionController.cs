using System.Security.Claims;
using EWallet.Data.Repositories;
using EWallet.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EWallet.Controllers;

[Authorize(Roles = "Client")]
public class TransactionController : Controller
{
    private readonly AccountRepository _accountRepository;
    private readonly TransactionRepository _transactionRepository;
    private readonly CategoryRepository _categoryRepository;

    public TransactionController(
        AccountRepository accountRepository,
        TransactionRepository transactionRepository,
        CategoryRepository categoryRepository)
    {
        _accountRepository = accountRepository;
        _transactionRepository = transactionRepository;
        _categoryRepository = categoryRepository;
    }

    // Afficher le formulaire
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new TransferViewModel();
        model.Categories = await _categoryRepository.GetAllAsync();
        return View(model);
    }

    // Recevoir le formulaire
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TransferViewModel model)
    {
        model.Categories = await _categoryRepository.GetAllAsync();

        if (!ModelState.IsValid)
            return View(model);

        // Récupérer le compte de l'utilisateur connecté
        var userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(userIdValue, out int userId))
            return Forbid();

        var account = await _accountRepository.GetByUserIdAsync(userId);

        if (account == null)
        {
            ModelState.AddModelError("", "Vous n'avez pas encore de compte.");
            return View(model);
        }

        // Faire le virement
        string? error = await _transactionRepository.CreateTransferAsync(
            account.IdAccount,
            model.NumeroCompteDestinataire,
            model.IdCategorie,
            model.Montant,
            model.Description);

        if (error != null)
        {
            ModelState.AddModelError("", error);
            return View(model);
        }

        // Succès : retour au portefeuille (la transaction apparaît dans l'historique)
        return RedirectToAction("Index", "Wallet");
    }
}
