using System.ComponentModel.DataAnnotations;
using EWallet.Models;

namespace EWallet.ViewModels;

public class TransferViewModel
{
    [Required(ErrorMessage = "Le numéro de compte est obligatoire.")]
    [Display(Name = "Compte destinataire")]
    public string NumeroCompteDestinataire { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le montant est obligatoire.")]
    [Range(0.01, 1000000, ErrorMessage = "Le montant doit être supérieur à 0.")]
    [Display(Name = "Montant")]
    public decimal Montant { get; set; }

    [Required(ErrorMessage = "Choisissez une catégorie.")]
    [Display(Name = "Catégorie")]
    public int IdCategorie { get; set; }

    [StringLength(250)]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    // Pour remplir la liste déroulante
    public List<Category> Categories { get; set; } = new();
}
