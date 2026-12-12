
using System.ComponentModel.DataAnnotations;
using EWallet.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace EWallet.ViewModels;

public class TransferViewModel
{
    [Required(ErrorMessage = "The recipient account number is required.")]
    [Display(Name = "Recipient account number")]
    public string NumeroCompteDestinataire { get; set; } = string.Empty;

    [Required(ErrorMessage = "The amount is required.")]
    [Range(0.01, 1000000, ErrorMessage = "The amount must be greater than 0.")]
    [Display(Name = "Amount")]
    public decimal Montant { get; set; }

    [Required(ErrorMessage = "Please select a category.")]
    [Display(Name = "Category")]
    public int IdCategorie { get; set; }

    [StringLength(250)]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    // Recipient verification and review
    [BindNever]
    public string? RecipientName { get; set; }

    [BindNever]
    public string? Currency { get; set; }

    // Pour remplir la liste déroulante
    public List<Category> Categories { get; set; } = new();
}
