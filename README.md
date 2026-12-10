# Frameworks de développement : projet Cinema (ASP.NET Core MVC)

| TP | Où le trouver |
|---|---|
| TP2 et TP3 : EF Core, CRUD, deux DbContext, seed data, MongoDB | branche `main` |
| TP4 : architecture en couches, repository générique, LINQ, Identity | branche `tp4` |

## TP4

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
