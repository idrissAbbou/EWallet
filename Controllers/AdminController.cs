using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EWallet.Data.Repositories;
using EWallet.Models;

namespace EWallet.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly AccountRepository _accountRepository;
    private readonly CategoryRepository _categoryRepository;

    public AdminController(
    AccountRepository accountRepository,
    CategoryRepository categoryRepository)
{
    _accountRepository = accountRepository;
    _categoryRepository = categoryRepository;
}
 
    public IActionResult Index()
    {
        return Content($"Welcome Admin: {User.Identity?.Name}");
    }
    public async Task<IActionResult> Categories()
{
    var categories = await _categoryRepository.GetAllAsync();

    return View(categories);
}
    [HttpGet]
    public IActionResult CreateCategory()
{
        return View();
}
    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCategory(Category category)
{
    int id = await _categoryRepository.CreateAsync(category);

    TempData["Success"] = "Category created successfully.";

    return RedirectToAction(nameof(Categories));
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
