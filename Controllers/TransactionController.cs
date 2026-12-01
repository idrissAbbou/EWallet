using System.Security.Claims;
using EWallet.Data.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using EWallet.Data;

namespace EWallet.Controllers;

[Authorize(Roles = "Client")]
public class TransactionController : Controller
{
    private readonly TransactionRepository _txRepo;
    private readonly AccountRepository _accRepo;
    private readonly SqlConnectionFactory _factory;

    public TransactionController(TransactionRepository txRepo, AccountRepository accRepo, SqlConnectionFactory factory)
    {
        _txRepo = txRepo; _accRepo = accRepo; _factory = factory;
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        // Load categories for dropdown
        await using var conn = _factory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("SELECT id_categorie, nom_categorie FROM dbo.Categories", conn);
        await using var rd = await cmd.ExecuteReaderAsync();
        var cats = new List<(int Id, string Nom)>();
        while (await rd.ReadAsync()) cats.Add((rd.GetInt32(0), rd.GetString(1)));
        ViewBag.Categories = cats;
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Create(string numeroDestinataire, int categorieId, decimal montant, string description)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var sender = await _accRepo.GetByUserIdAsync(userId);
        if (sender == null) { TempData["Error"] = "Vous n'avez pas de compte."; return RedirectToAction("Index", "Wallet"); }

        var receiverId = await _txRepo.GetAccountIdByNumeroAsync(numeroDestinataire);
        if (receiverId == null) { TempData["Error"] = "Numéro destinataire introuvable."; return RedirectToAction(nameof(Create)); }
        if (receiverId == sender.IdAccount) { TempData["Error"] = "Impossible de transférer vers vous-même."; return RedirectToAction(nameof(Create)); }

        var (ok, msg) = await _txRepo.CreateTransferAsync(sender.IdAccount, receiverId.Value, categorieId, montant, description);
        if (!ok) { TempData["Error"] = msg; return RedirectToAction(nameof(Create)); }

        TempData["Success"] = msg;
        return RedirectToAction("Index", "Wallet");
    }
}