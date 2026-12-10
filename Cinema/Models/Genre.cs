using System.ComponentModel.DataAnnotations;

namespace Cinema.Models;

public class Genre
{
    public Guid Id { get; set; }

    [Display(Name = "Nom")]
    [Required(ErrorMessage = "Le nom du genre est obligatoire.")]
    public string Name { get; set; } = string.Empty;

    public ICollection<Movie> Movies { get; set; } = new List<Movie>();
}
