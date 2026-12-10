using System.ComponentModel.DataAnnotations;

namespace Cinema.ViewModels;

public class ReviewInput
{
    [Display(Name = "Votre nom")]
    [Required(ErrorMessage = "Indiquez votre nom.")]
    [StringLength(50, ErrorMessage = "Le nom ne doit pas dépasser {1} caractères.")]
    public string Author { get; set; } = "";

    [Display(Name = "Note")]
    [Range(1, 5, ErrorMessage = "La note doit être comprise entre {1} et {2}.")]
    public int Rating { get; set; } = 5;

    [Display(Name = "Commentaire")]
    [StringLength(1000, ErrorMessage = "Le commentaire ne doit pas dépasser {1} caractères.")]
    public string? Comment { get; set; }

    [Display(Name = "Étiquettes (séparées par des virgules)")]
    public string? Tags { get; set; }

    [Display(Name = "Contient un spoiler")]
    public bool Spoiler { get; set; }

    [Display(Name = "Langue")]
    public string? Language { get; set; }
}
