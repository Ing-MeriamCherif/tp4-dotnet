# TP4 : architecture en couches, LINQ et Identity (projet Cinema, ASP.NET Core MVC)

Suite du projet Cinema des TP2 et TP3 (dépôt https://github.com/Ing-MeriamCherif/tp-dotnet).
L'historique Git contient les commits des TP précédents, puis au moins un commit par partie du TP4.

## Livrables

- Compte rendu complet (réponses Q1 à Q11, SQL généré, scénario de la partie III, difficultés rencontrées) :
  [`docs/TP4-compte-rendu.md`](docs/TP4-compte-rendu.md), version PDF : [`docs/TP4-compte-rendu.pdf`](docs/TP4-compte-rendu.pdf)
- Traces brutes des tests : [`docs/traces/`](docs/traces)

### Lancer le projet

```bash
docker compose up -d
cd Cinema
dotnet tool restore
dotnet ef database update --context CatalogDbContext
dotnet ef database update --context RentalDbContext
dotnet ef database update --context AppIdentityDbContext
dotnet user-secrets set "AdminAccount:Password" "<mot de passe : 8 caractères, 1 chiffre, 1 majuscule>"
dotnet run
```

Application : http://localhost:5129. Le compte administrateur `admin@cinema.local` est créé au démarrage
avec le mot de passe lu dans les User Secrets.
