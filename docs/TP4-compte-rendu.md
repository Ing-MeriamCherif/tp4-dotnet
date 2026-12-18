# TP4 : architecture en couches, Repository générique et Identity

Projet **Cinema** (ASP.NET Core MVC, .NET 10, EF Core 10.0.16, MongoDB.Driver 3.14).
Branche `tp4` du dépôt. La branche `main` garde l'état validé des TP2 et TP3.

## Sommaire

1. [Lancer le projet](#lancer-le-projet)
2. [Architecture obtenue](#architecture-obtenue)
3. [Réponses aux questions Q1 à Q11](#réponses-aux-questions)
4. [Requêtes LINQ et SQL généré](#requêtes-linq-et-sql-généré)
5. [Partie III : scénario déroulé](#partie-iii--scénario-déroulé)
6. [Ce qui n'a pas marché et comment je l'ai résolu](#ce-qui-na-pas-marché-et-comment-je-lai-résolu)
7. [Historique des commits](#historique-des-commits)

---

## Lancer le projet

```bash
docker compose up -d                       # SQL Server 2022 (port 1433) et MongoDB 7 (port 27017)
cd Cinema
dotnet tool restore
dotnet ef database update --context CatalogDbContext
dotnet ef database update --context RentalDbContext
dotnet ef database update --context AppIdentityDbContext

# mot de passe du compte admin : jamais dans le code ni dans appsettings.json
dotnet user-secrets set "AdminAccount:Password" "<mot de passe : 8 caractères, 1 chiffre, 1 majuscule>"
dotnet run                                  # http://localhost:5129
```

L'e-mail de l'administrateur (`admin@cinema.local`) est dans `appsettings.json`, car ce n'est pas un secret.
Le mot de passe est lu par `IConfiguration` (clé `AdminAccount:Password`), qui fusionne `appsettings.json`, les User Secrets
(en Development) et les variables d'environnement. En production, on utilise la variable `AdminAccount__Password`.
Le code qui le lit est dans `Data/IdentitySeeder.cs` :

```csharp
var email = config["AdminAccount:Email"];
var password = config["AdminAccount:Password"];
if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
{
    logger.LogWarning("Compte administrateur non créé : AdminAccount:Email ou AdminAccount:Password absent ...");
    return;
}
```

Le fichier `secrets.json` est stocké hors du dépôt (`~/.microsoft/usersecrets/<UserSecretsId>/secrets.json`).
Le `.csproj` ne contient que l'identifiant `UserSecretsId`.

---

## Architecture obtenue

```
Cinema/
├─ Controllers/     MovieController, GenreController, RentalController, CustomerController,
│                   ReviewController, StatsController, UserManagementController
├─ Models/          Movie, Genre, Customer, MembershipType, Rental, Review, ApplicationUser
├─ ViewModels/      MovieListItemVm, GenreMovieCountVm, MostRentedMovieVm, RentalHistoryItemVm,
│                   RentalDetailsVm, PagedResult<T>, MovieDetailsViewModel, UserListItemVm, ...
├─ Data/            CatalogDbContext, RentalDbContext, AppIdentityDbContext, IdentitySeeder
├─ Repositories/    IGenericRepository<T>, GenericRepository<T>, IUnitOfWork, UnitOfWork,
│                   IMovieRepository, MovieRepository, IReviewRepository, ReviewRepository
├─ Services/        IMovieService, IRentalService, IGenreService, ICustomerService,
│                   IReviewService, ICustomerAccountService (+ implémentations)
├─ Areas/Identity/  pages scaffoldées Register, Login, Logout
└─ Views/
```

| Base | Contexte / accès | Contenu |
|---|---|---|
| `CinemaDb` | `CatalogDbContext` | Movies, Genres |
| `CinemaRentalDb` (schéma `rental`) | `RentalDbContext` | Customers, MembershipTypes, Rentals |
| `CinemaIdentityDb` | `AppIdentityDbContext` | tables `AspNet*` |
| MongoDB `CinemaReviews` | `ReviewRepository` | avis |

**Règle de dépendance respectée.** Aucun contrôleur ne référence un DbContext. Chaque chaîne suit
Controller → Service → Repository → DbContext. Vérification :

```bash
$ grep -rln "DbContext" Controllers/
(aucun résultat)
```

`UserManagementController` et `RentalController` utilisent `UserManager<ApplicationUser>`. C'est l'API publique d'Identity, pas un DbContext.

---

## Réponses aux questions

### Q1. InvalidOperationException à la résolution du repository

**Erreur obtenue** avec la première version (`GenericRepository<T>(DbContext context)` et l'enregistrement du sujet) :

```
fail: Microsoft.AspNetCore.Diagnostics.DeveloperExceptionPageMiddleware[1]
      An unhandled exception has occurred while executing the request.
      System.InvalidOperationException: Unable to resolve service for type 'Microsoft.EntityFrameworkCore.DbContext' while attempting to activate 'Cinema.Repositories.GenericRepository`1[Cinema.Models.Genre]'.
         at Microsoft.Extensions.DependencyInjection.ServiceLookup.CallSiteFactory.CreateArgumentCallSites(ServiceIdentifier serviceIdentifier, Type implementationType, CallSiteChain callSiteChain, ParameterInfo[] parameters, Boolean throwIfCallSiteNotFound)
         at Microsoft.Extensions.DependencyInjection.ServiceLookup.CallSiteFactory.CreateConstructorCallSite(ResultCache lifetime, ServiceIdentifier serviceIdentifier, Type implementationType, CallSiteChain callSiteChain)
         at Microsoft.Extensions.DependencyInjection.ServiceLookup.CallSiteFactory.CreateOpenGeneric(ServiceDescriptor descriptor, ServiceIdentifier serviceIdentifier, CallSiteChain callSiteChain, Int32 slot, Boolean throwOnConstraintViolation)
         at Microsoft.Extensions.DependencyInjection.ServiceLookup.CallSiteFactory.TryCreateOpenGeneric(ServiceIdentifier serviceIdentifier, CallSiteChain callSiteChain)
         at Microsoft.Extensions.DependencyInjection.ServiceLookup.CallSiteFactory.CreateCallSite(ServiceIdentifier serviceIdentifier, CallSiteChain callSiteChain)
         at Microsoft.Extensions.DependencyInjection.ServiceLookup.CallSiteFactory.GetCallSite(ServiceIdentifier serviceIdentifier, CallSiteChain callSiteChain)
         at Microsoft.Extensions.DependencyInjection.ServiceProvider.CreateServiceAccessor(ServiceIdentifier serviceIdentifier)
         at System.Collections.Concurrent.ConcurrentDictionary`2.GetOrAdd(TKey key, Func`2 valueFactory)
         at Microsoft.Extensions.DependencyInjection.ServiceProvider.GetService(ServiceIdentifier serviceIdentifier, ServiceProviderEngineScope serviceProviderEngineScope)
         at lambda_method25(Closure, IServiceProvider, Object[])
         at Microsoft.AspNetCore.Mvc.Controllers.ControllerFactoryProvider.<>c__DisplayClass6_0.<CreateControllerFactory>g__CreateController|0(ControllerContext controllerContext)
         at Microsoft.AspNetCore.Mvc.Infrastructure.ControllerActionInvoker.Next(State& next, Scope& scope, Object& state, Boolean& isCompleted)
```


![page d'erreur en Development, `GET /Genre` avec la première version du repository (reproduite sur le commit I.2)](captures/Q1-erreur-resolution-dbcontext.png)
*Capture : page d'erreur en Development, `GET /Genre` avec la première version du repository (reproduite sur le commit I.2)*

**Pourquoi.** Le constructeur de `GenericRepository<T>` demande un `DbContext`, c'est-à-dire la classe de base abstraite.
`AddDbContext<CatalogDbContext>()` et `AddDbContext<RentalDbContext>()` n'enregistrent que les types **concrets**
(`CatalogDbContext`, `RentalDbContext` et leurs `DbContextOptions<>`), jamais `DbContext`.
Le conteneur ne trouve donc aucun service pour ce type et lève l'exception.
L'erreur n'apparaît qu'à la première requête qui demande un `IGenericRepository<Genre>`, et non au démarrage :
`ValidateOnBuild` ne peut pas vérifier un générique ouvert (`typeof(IGenericRepository<>)`), car il ne sait pas d'avance quels `T` seront demandés.

Le fait d'avoir **deux** DbContext rend le problème plus profond qu'un simple oubli d'enregistrement.
Si l'on écrivait `AddScoped<DbContext, CatalogDbContext>()`, le conteneur renverrait **toujours** le catalogue (la dernière
inscription gagne). `IGenericRepository<Customer>` planterait alors avec
« Cannot create a DbSet for 'Customer' because this type is not included in the model for the context ».
Un repository générique a besoin du contexte **qui contient T**, et ce choix dépend de T.

**Solution retenue.** Les deux contextes sont exposés comme `DbContext`, et le repository choisit celui dont le modèle contient `T` :

```csharp
// Program.cs
builder.Services.AddScoped<DbContext>(sp => sp.GetRequiredService<CatalogDbContext>());
builder.Services.AddScoped<DbContext>(sp => sp.GetRequiredService<RentalDbContext>());
builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));

// Repositories/GenericRepository.cs
public GenericRepository(IEnumerable<DbContext> contexts)
{
    var owners = contexts.Where(c => c.Model.FindEntityType(typeof(T)) is not null).ToList();
    Context = owners.Count switch
    {
        1 => owners[0],
        0 => throw new InvalidOperationException($"Aucun DbContext enregistré ne contient l'entité {typeof(T).Name}."),
        _ => throw new InvalidOperationException($"L'entité {typeof(T).Name} est mappée dans plusieurs DbContext ..."),
    };
    Set = Context.Set<T>();
}
```

Les fabriques `sp => sp.GetRequiredService<CatalogDbContext>()` renvoient **la même instance scoped** que celle reçue par
les autres repositories et par le `UnitOfWork`. Un seul `SaveChanges` valide donc tout le cas d'utilisation.
`AppIdentityDbContext` n'est volontairement pas exposé comme `DbContext` : les données d'Identity ne passent que par `UserManager`.

**Comparaison avec les alternatives.**

| | Notre choix : contexte trouvé par le modèle | Paramètre `TContext` : `GenericRepository<TContext, T>` | Repositories spécifiques par contexte |
|---|---|---|---|
| Ce que voit le service | `IGenericRepository<Movie>` | `IGenericRepository<CatalogDbContext, Movie>` | `ICatalogRepository<Movie>`, `IRentalRepository<Customer>` |
| Enregistrement du sujet `typeof(IGenericRepository<>)` | conservé | à remplacer par `typeof(IGenericRepository<,>)` | deux enregistrements |
| Fuite du détail « quelle base ? » vers les services | non | oui, le type du contexte apparaît dans chaque service | oui, dans le nom de l'interface |
| Erreur si T est dans le mauvais contexte | à la résolution, avec un message clair | à l'exécution aussi (`CatalogDbContext, Customer` compile) | à l'exécution aussi |
| Code dupliqué | aucun | aucun | deux classes presque identiques |

Le paramètre `TContext` est plus explicite, mais il oblige la couche Service à savoir dans quelle base vit chaque entité.
C'est justement ce que le Repository doit cacher. Et il n'apporte pas de vraie sécurité à la compilation,
puisque `IGenericRepository<CatalogDbContext, Customer>` compile quand même. Notre solution garde l'interface du sujet,
s'étend à un 3ᵉ contexte avec une seule ligne dans `Program.cs`, et échoue avec un message explicite.
**Sa limite** : le choix se fait à l'exécution, et chaque repository reçoit les deux contextes. C'est peu coûteux, car un
`DbContext` n'ouvre sa connexion qu'à la première requête. Une entité mappée dans deux contextes est refusée explicitement,
et il faut alors un repository spécifique.

### Q2. Où appeler SaveChangesAsync() ?

**Ni dans le repository, ni directement dans le service : dans une Unit of Work appelée par le service.**

- **Dans le repository** (`AddAsync` qui sauvegarde aussitôt), chaque opération serait validée séparément. Un cas d'utilisation
  qui touche plusieurs entités (un ajout et une modification) ne pourrait plus être atomique, et le service perdrait le
  contrôle du moment de validation. Le repository doit seulement préparer les changements.
- **Dans le service via le DbContext**, ce serait interdit par la règle de dépendance : le service ne doit pas connaître le DbContext.
- **Unit of Work** (`Repositories/IUnitOfWork.cs`) : le service prépare les changements à travers un ou plusieurs repositories,
  puis décide quand les valider. Tous les repositories d'une requête HTTP partagent le même DbContext scoped, donc un seul
  `SaveChanges` envoie tout dans **une transaction SQL**.

```csharp
public interface IUnitOfWork
{
    Task<int> SaveCatalogAsync(CancellationToken ct = default);
    Task<int> SaveRentalAsync(CancellationToken ct = default);
    Task<int> SaveChangesAsync(CancellationToken ct = default);   // les deux, l'un après l'autre
}
```

Avec deux bases, une seule méthode `SaveChanges` ne suffit pas, car l'**ordre** compte. `RentalService.RentAsync`
valide d'abord le catalogue (réservation du film, protégée par `RowVersion`), puis la location. Si la seconde échoue,
il compense la première. C'est pour cela que la Unit of Work expose `SaveCatalogAsync` et `SaveRentalAsync` séparément :
il n'existe pas de transaction commune aux deux bases.

### Q3. Pourquoi IReviewRepository n'hérite pas d'IGenericRepository&lt;T&gt;

`IGenericRepository<T>` est un contrat pensé pour EF Core :

- `Update` et `Remove` ne font que **marquer** l'entité dans le ChangeTracker, et l'écriture a lieu plus tard via la Unit of Work.
  MongoDB n'a ni ChangeTracker ni Unit of Work : `InsertOne`, `ReplaceOne` et `DeleteOne` écrivent **immédiatement**.
  La même méthode aurait donc un comportement différent selon l'implémentation (violation du principe de substitution de Liskov).
- `GetByIdAsync(object id)` suppose une clé passée à `DbSet.FindAsync`. Un avis a un `ObjectId` sous forme de chaîne.
- `Query()` renvoie un `IQueryable` traduit en SQL. Le provider LINQ de MongoDB ne gère pas les mêmes opérateurs
  (pas d'`Include`, et `GroupBy`/`Join` se traduisent en pipelines d'agrégation), et le code appelant changerait de sens sans prévenir.
- Les avis n'ont pas besoin de `Update`/`Remove` (ils sont ajoutés puis lus). Hériter du générique imposerait des méthodes
  inutiles ou des `NotImplementedException` (violation du principe de ségrégation des interfaces).

`IReviewRepository` expose donc seulement ce dont l'application a besoin : `GetByMovieAsync`, `AddAsync` et
`AverageRatingAsync`, qui fait `$match` puis `$group` côté serveur. Autre différence : il est enregistré en **singleton**,
car `IMongoClient` et `IMongoCollection<T>` sont thread-safe. Les repositories EF sont scoped, comme leur DbContext.

### Q4. Historique de location : une jointure entre deux contextes

**Pourquoi une jointure LINQ ne peut pas devenir un seul SQL.** Chaque DbContext a son propre modèle, son propre
provider et **sa propre connexion** vers une base différente (`CinemaDb` et `CinemaRentalDb`). Une requête LINQ est traduite
par **un seul** contexte, en **une seule** commande envoyée sur **une seule** connexion. EF Core refuse donc de mélanger
deux contextes. Essai réalisé avec `rental.Rentals.Join(catalog.Movies, ...)` :

```
System.InvalidOperationException: Cannot use multiple context instances within a single query execution. Ensure the query uses a single context instance.
```

SQL Server saurait faire une requête entre deux bases du même serveur (noms en trois parties), mais EF ne la génère pas.
Et rien ne garantit que les deux bases restent sur le même serveur : la location pourrait aussi bien être dans MongoDB.

**Stratégie en deux requêtes** (`RentalService.GetRentalHistoryAsync`) :

```csharp
var rentals = await _rentals.Query().AsNoTracking()          // requête 1 : base location
    .Where(r => r.CustomerId == customerId)
    .OrderByDescending(r => r.RentedAt)
    .ToListAsync();

var ids = rentals.Select(r => r.MovieId).Distinct().ToList();
var titles = await _movies.Query()                           // requête 2 : base catalogue, une seule fois
    .Where(m => ids.Contains(m.Id))
    .Select(m => new { m.Id, m.Name })
    .ToDictionaryAsync(m => m.Id, m => m.Name);

return rentals.Select(r => new RentalHistoryItemVm(r.Id, r.MovieId, titles[r.MovieId] /* ou "supprimé" */, r.RentedAt)).ToList();
```

SQL réellement exécuté :

```sql
-- requête 1 (CinemaRentalDb)
SELECT [r].[Id], [r].[CustomerId], [r].[MovieId], [r].[RentedAt]
FROM [rental].[Rentals] AS [r]
WHERE [r].[CustomerId] = @customerId
ORDER BY [r].[RentedAt] DESC

-- requête 2 (CinemaDb)
SELECT [m].[Id], [m].[Name]
FROM [Movies] AS [m]
WHERE [m].[Id] IN (@ids1, @ids2, @ids3)
```

**Le piège N+1 évité.** La version naïve fait une requête pour les locations, puis **une requête par location** pour
chercher le titre (`foreach (var r in rentals) await _movies.GetByIdAsync(r.MovieId)`). Ça fait 1 + N allers-retours :
1 + 50 requêtes pour un client qui a 50 locations. Notre version fait **toujours 2 requêtes**, quel que soit N.
Un film supprimé du catalogue entre-temps affiche « Film #id (supprimé) » au lieu de faire planter la page.
Limite : la liste `IN (...)` est passée en paramètres, et SQL Server en accepte au maximum 2 100. Pour un historique
gigantesque, il faudrait découper la liste en lots.

La même stratégie sert pour `GetAllAsync` (page admin des locations), la requête n°10 et la requête n°11.


![page « Requêtes LINQ » (`/Stats`) : historique de Sara Test, titres lus dans le catalogue et locations dans la base location](captures/Q4-historique-deux-contextes.png)
*Capture : page « Requêtes LINQ » (`/Stats`) : historique de Sara Test, titres lus dans le catalogue et locations dans la base location*

### Q5. MovieService enregistré en singleton : captive dependency

**En Development**, l'application **refuse de démarrer**. `ValidateScopes` et `ValidateOnBuild` sont activés par défaut dans cet environnement :

```
Unhandled exception. System.AggregateException: Some services are not able to be constructed (Error while validating the service descriptor 'ServiceType: Cinema.Services.IMovieService Lifetime: Singleton ImplementationType: Cinema.Services.MovieService': Cannot consume scoped service 'Cinema.Repositories.IMovieRepository' from singleton 'Cinema.Services.IMovieService'.) (Error while validating the service descriptor 'ServiceType: Cinema.Services.IGenreService Lifetime: Scoped ImplementationType: Cinema.Services.GenreService': Cannot consume scoped service 'Cinema.Repositories.IMovieRepository' from singleton 'Cinema.Services.IMovieService'.)
 ---> System.InvalidOperationException: Error while validating the service descriptor 'ServiceType: Cinema.Services.IMovieService Lifetime: Singleton ImplementationType: Cinema.Services.MovieService': Cannot consume scoped service 'Cinema.Repositories.IMovieRepository' from singleton 'Cinema.Services.IMovieService'.
 ---> System.InvalidOperationException: Cannot consume scoped service 'Cinema.Repositories.IMovieRepository' from singleton 'Cinema.Services.IMovieService'.
   at Microsoft.Extensions.DependencyInjection.ServiceLookup.CallSiteValidator.VisitCallSite(ServiceCallSite callSite, CallSiteValidatorState argument)
```

**En Production** (validation désactivée), l'application démarre, mais un seul `MovieService` est créé pour toute la durée
de l'application. Il reçoit un `IMovieRepository` et donc un `CatalogDbContext` résolus depuis le conteneur **racine** :
ce contexte ne sera jamais libéré et il est **partagé par toutes les requêtes HTTP**. Test réalisé avec 3 vagues de 20 requêtes simultanées :

```
MovieService enregistré en AddSingleton, application lancée en Production (pas de validation des scopes).
3 vagues de 20 requêtes GET /Movie simultanées :
  vague 1 : 1 x 200, 19 x 500
  vague 2 : 1 x 200, 19 x 500
  vague 3 : 20 x 500

Exceptions relevées dans les logs :
    171 System.InvalidOperationException: A second operation was started on this context instance before a previous operation completed. This is usually caused by different threads concurrently using th
      3 System.InvalidOperationException: BeginExecuteReader requires an open and available Connection. The connection
```

**Captive dependency** : un service à durée de vie longue (singleton) « capture » une dépendance à durée de vie courte (scoped)
et la garde au-delà de sa durée prévue. Ici, le `DbContext` qui devait vivre le temps d'une requête vit autant que l'application. Conséquences :

- **erreurs de concurrence** : un `DbContext` n'est pas thread-safe, d'où « A second operation was started on this context instance… » ;
- **données périmées** : le ChangeTracker renvoie les entités déjà suivies au lieu des valeurs à jour ;
- **fuite mémoire** : le ChangeTracker grossit sans fin, car le contexte n'est jamais libéré ;
- même problème en cascade pour `GenreService`, qui dépend de `IMovieService`.

Correction : `AddScoped<IMovieService, MovieService>()`. Règle à retenir : un service ne doit jamais dépendre d'un service
dont la durée de vie est plus courte que la sienne. Si un singleton a vraiment besoin d'accéder à la base, il passe par
`IDbContextFactory<T>` ou `IServiceScopeFactory` pour créer un contexte de courte durée à chaque usage.

### Q6. Où placer Identity ?

**Dans un troisième contexte dédié, `AppIdentityDbContext`, avec sa propre base `CinemaIdentityDb`.**

- **Une responsabilité par contexte.** `CatalogDbContext` décrit le catalogue et `RentalDbContext` décrit l'activité de location.
  Les comptes, mots de passe hachés, rôles, jetons et connexions externes sont des données de **sécurité**. Elles ne relèvent ni de l'un ni de l'autre.
- **L'héritage est imposé.** Le contexte Identity doit hériter de `IdentityDbContext<ApplicationUser>`. Le mettre dans le catalogue
  ferait de `CatalogDbContext` un contexte Identity, et ses migrations contiendraient les 7 tables `AspNet*`.
- **Cycle de vie et migrations indépendants.** Les montées de version d'Identity (nouveaux champs, jetons) ont leur propre historique
  (`Migrations/Identity`), sans toucher aux migrations métier.
- **Sécurité et déploiement.** La base des comptes peut être sauvegardée, chiffrée ou isolée séparément, et réutilisée par une autre application.
- **Coût accepté** : le lien utilisateur → client traverse deux bases, comme le lien location → film.

**Pourquoi `ApplicationUser.CustomerId` n'a pas de clé étrangère.** L'utilisateur est dans `CinemaIdentityDb`, le client dans
`CinemaRentalDb`. Une contrainte `FOREIGN KEY` SQL Server ne peut pas référencer une table d'une autre base, et EF Core ne modélise
de relation qu'à l'intérieur d'un même contexte. `CustomerId` est donc une **référence logique** (`int?`, avec un simple index),
et c'est le code (`CustomerAccountService.EnsureCustomerAsync`) qui garantit la cohérence.

Tables créées par la migration `InitialIdentity` (colonne `City` visible) :

```
Table
-----
__EFMigrationsHistory
AspNetRoleClaims
AspNetRoles
AspNetUserClaims
AspNetUserLogins
AspNetUserRoles
AspNetUsers
AspNetUserTokens
Colonne Type Octets Nullable
------- ---- ------ --------
Id nvarchar 900 0
City nvarchar 200 1
CustomerId int 4 1
UserName nvarchar 512 1
NormalizedUserName nvarchar 512 1
Email nvarchar 512 1
NormalizedEmail nvarchar 512 1
EmailConfirmed bit 1 0
PasswordHash nvarchar -1 1
SecurityStamp nvarchar -1 1
ConcurrencyStamp nvarchar -1 1
PhoneNumber nvarchar -1 1
PhoneNumberConfirmed bit 1 0
TwoFactorEnabled bit 1 0
LockoutEnd datetimeoffset 10 1
LockoutEnabled bit 1 0
AccessFailedCount int 4 0
```


![tables `AspNet*` de `CinemaIdentityDb` et colonnes `City` et `CustomerId` de `AspNetUsers` (requêtes sqlcmd dans le conteneur SQL Server)](captures/Q6-tables-identity-city.png)
*Capture : tables `AspNet*` de `CinemaIdentityDb` et colonnes `City` et `CustomerId` de `AspNetUsers` (requêtes sqlcmd dans le conteneur SQL Server)*

### Q7. Inverser UseAuthentication() et UseAuthorization()

Test réalisé en plaçant `app.UseAuthorization();` **avant** `app.UseAuthentication();` :

```
Program.cs : app.UseAuthorization(); puis app.UseAuthentication();  (ordre inversé)

POST login admin                -> HTTP 302 Location: /  (cookie reçu : True)
GET /Genre/Create                -> HTTP 302 Location: http://localhost:5129/Identity/Account/Login?ReturnUrl=%2FGenre%2FCreate
GET /Rental/MesLocations         -> HTTP 302 Location: http://localhost:5129/Identity/Account/Login?ReturnUrl=%2FRental%2FMesLocations
GET /UserManagement              -> HTTP 302 Location: http://localhost:5129/Identity/Account/Login?ReturnUrl=%2FUserManagement
GET /Movie (anonyme autorisé)   -> HTTP 200 ; barre de navigation : utilisateur affiché = True, lien Utilisateurs = True
```


![ordre inversé : l'admin, connecté (son e-mail est dans la barre), est renvoyé vers Login en ouvrant `/Genre/Create`](captures/Q7-ordre-inverse-admin-renvoye-login.png)
*Capture : ordre inversé : l'admin, connecté (son e-mail est dans la barre), est renvoyé vers Login en ouvrant `/Genre/Create`*

**Comportement observé.** La connexion réussit et le cookie est bien envoyé, mais **toutes** les pages protégées
redirigent vers la page de connexion, même pour l'administrateur. Si l'on se reconnecte, on revient sur Login : c'est une boucle.

**Explication.** Les middlewares s'exécutent dans l'ordre du pipeline. `UseAuthentication` lit le cookie et remplit
`HttpContext.User`. Si `UseAuthorization` passe avant, il évalue `[Authorize]` sur un `User` encore **anonyme**, conclut
« non authentifié » et déclenche un *challenge* (302 vers Login). Les pages anonymes s'affichent bien, et la barre de navigation
montre même l'utilisateur connecté, car l'authentification a lieu juste après, avant l'exécution de la vue.
C'est trompeur : l'application semble connectée, mais rien de protégé ne s'ouvre.

### Q8. Inscription : un utilisateur (base Identity) et un client (base location)

**Si la seconde écriture échoue**, l'utilisateur existe et peut se connecter, mais il n'a pas de client. Il ne peut donc ni louer
ni voir ses locations. Autre cas : le client a été créé, mais `CustomerId` n'a pas été enregistré sur l'utilisateur. On obtient
alors un client orphelin, et un nouvel essai en créerait un doublon. Il n'existe aucune transaction commune aux deux bases.

**Stratégie 1 : compensation.** Si la création du client échoue, on supprime l'utilisateur (`UserManager.DeleteAsync`) et on affiche une erreur.
Défauts : l'inscription échoue chaque fois que la base location est indisponible, et la compensation peut elle-même échouer.

**Stratégie 2 : création paresseuse.** L'inscription ne dépend plus de la base location. Le client est créé, ou retrouvé,
la première fois qu'on en a besoin (louer, consulter « Mes locations »).

**Choix : création à l'inscription avec repli paresseux idempotent**, la solution la plus robuste :

```csharp
// Register.cshtml.cs, après CreateAsync réussi
await _userManager.AddToRoleAsync(user, IdentitySeeder.CustomerRole);
try { await _customerAccounts.EnsureCustomerAsync(user, Input.FullName); }
catch (Exception ex) { _logger.LogWarning(ex, "Client non créé à l'inscription : il sera créé à la première location"); }

// CustomerAccountService.EnsureCustomerAsync : appelée aussi par RentForUserAsync et GetMyRentalsAsync
// 1. CustomerId présent et client existant  -> on le réutilise
// 2. sinon un client avec le même e-mail     -> on le relie (pas de doublon après un échec partiel)
// 3. sinon on crée le client, puis on enregistre CustomerId sur l'utilisateur
```

L'inscription ne casse jamais à cause de la base location, et l'état finit toujours par devenir cohérent.
L'opération est **idempotente** : la relancer après un échec partiel ne crée pas de doublon, grâce à la recherche par e-mail.
Limite connue : deux toutes premières requêtes simultanées du même utilisateur pourraient créer deux clients.
Un index unique sur `Customers.Email` fermerait ce cas.

Trace : l'utilisateur `sara.test@example.com` (ville Sfax) a été créé avec le rôle Customer et relié au client n°2003, qui porte le même e-mail.

### Q9. Non connecté ou connecté sans le rôle, sur [Authorize(Roles = "Admin")]

```
GET /Genre/Create  ([Authorize(Roles = "Admin")])

Anonyme (navigateur)                                    HTTP 302  Location: http://localhost:5129/Identity/Account/Login?ReturnUrl=%2FGenre%2FCreate
Client connecté sans le rôle Admin (navigateur)         HTTP 302  Location: http://localhost:5129/Identity/Account/AccessDenied?ReturnUrl=%2FGenre%2FCreate

Anonyme, requête AJAX (X-Requested-With)                HTTP 401  Location: http://localhost:5129/Identity/Account/Login?ReturnUrl=%2FGenre%2FCreate
Client sans rôle Admin, requête AJAX                    HTTP 403  Location: http://localhost:5129/Identity/Account/AccessDenied?ReturnUrl=%2FGenre%2FCreate

Client, en suivant la redirection : URL finale http://localhost:5129/Identity/Account/AccessDenied?ReturnUrl=%2FGenre%2FCreate | HTTP 200 | titre: Access denied
```

| Situation | Signification | Navigateur | Requête AJAX / API |
|---|---|---|---|
| Non connecté | **401 Unauthorized** : « qui êtes-vous ? » | 302 vers `/Identity/Account/Login?ReturnUrl=…` | 401 |
| Connecté sans le rôle | **403 Forbidden** : « je sais qui vous êtes, mais c'est interdit » | 302 vers `/Identity/Account/AccessDenied?ReturnUrl=…` (page en 200) | 403 |

Le handler cookie d'Identity transforme le *challenge* (401) et le *forbid* (403) en redirections pour un navigateur.
Pour une requête AJAX, il renvoie les vrais codes.


![un client connecté ouvre `/Genre/Create` : redirection vers la page Access denied](captures/III-6-client-acces-refuse.png)
*Capture : un client connecté ouvre `/Genre/Create` : redirection vers la page Access denied*

Matrice complète testée pour les trois profils :

```
login client: (302, '/')
login admin : (302, '/')
route                        anonyme                                       client                                        admin
/Movie                       200                                           200                                           200 
/Movie/Details/1             200                                           200                                           200 
/Movie/Create                302 -> http://localhost:5129/Identity/Account/Login 302 -> http://localhost:5129/Identity/Account/AccessDenied 200 
/Movie/Edit/1                302 -> http://localhost:5129/Identity/Account/Login 302 -> http://localhost:5129/Identity/Account/AccessDenied 200 
/Movie/Delete/1              302 -> http://localhost:5129/Identity/Account/Login 302 -> http://localhost:5129/Identity/Account/AccessDenied 200 
/Genre                       200                                           200                                           200 
/Genre/Create                302 -> http://localhost:5129/Identity/Account/Login 302 -> http://localhost:5129/Identity/Account/AccessDenied 200 
/Genre/Edit/79e6f638-d7e7-4f63-8365-f172cb925381 302 -> http://localhost:5129/Identity/Account/Login 302 -> http://localhost:5129/Identity/Account/AccessDenied 200 
/Genre/Delete/79e6f638-d7e7-4f63-8365-f172cb925381 302 -> http://localhost:5129/Identity/Account/Login 302 -> http://localhost:5129/Identity/Account/AccessDenied 200 
/Rental/MesLocations         302 -> http://localhost:5129/Identity/Account/Login 200                                           200 
/Rental                      302 -> http://localhost:5129/Identity/Account/Login 302 -> http://localhost:5129/Identity/Account/AccessDenied 200 
/UserManagement              302 -> http://localhost:5129/Identity/Account/Login 302 -> http://localhost:5129/Identity/Account/AccessDenied 200 
/Customer                    302 -> http://localhost:5129/Identity/Account/Login 302 -> http://localhost:5129/Identity/Account/AccessDenied 200 
/Stats                       302 -> http://localhost:5129/Identity/Account/Login 302 -> http://localhost:5129/Identity/Account/AccessDenied 200 
```

### Q10. Deux clients louent le même film au même instant

**Scénario sans protection** (`Movie` sans jeton de concurrence) :

| t | Client A | Client B |
|---|---|---|
| 1 | lit le film 7 : `IsAvailable = true` | |
| 2 | | lit le film 7 : `IsAvailable = true` |
| 3 | `UPDATE Movies SET IsAvailable = 0 WHERE Id = 7` → 1 ligne | |
| 4 | | `UPDATE Movies SET IsAvailable = 0 WHERE Id = 7` → 1 ligne, aucune erreur |
| 5 | `INSERT Rentals (film 7, client A)` | `INSERT Rentals (film 7, client B)` |

Les deux vérifications (t1, t2) ont lieu avant les deux écritures. Le film est loué **deux fois**.


**Reproduction réelle.** Protection retirée temporairement (`Property(m => m.RowVersion).IsConcurrencyToken(false)` dans
`CatalogDbContext`), puis 20 clients connectés cliquent « Louer » sur le même film au même instant :
16 sont arrêtés par la vérification `IsAvailable`, mais **4 locations sont enregistrées pour le même film**
(trace : `docs/traces/q10-sans-protection.txt`).

![sans protection, page « Toutes les locations » de l'admin filtrée sur le film du test : le même film loué 4 fois](captures/Q10a-sans-protection-film-loue-4-fois.png)
*Capture : sans protection, page « Toutes les locations » de l'admin filtrée sur le film du test : le même film loué 4 fois*

**Protection mise en place.** `Movie.RowVersion` (`[Timestamp]`, colonne `rowversion` ajoutée par la migration `MovieConstraints`)
sert de jeton de concurrence optimiste. EF ajoute l'ancienne valeur dans la clause `WHERE` (SQL relevé dans les logs) :

```sql
UPDATE [Movies] SET [IsAvailable] = @p0
OUTPUT INSERTED.[RowVersion]
WHERE [Id] = @p1 AND [RowVersion] = @p2;
```

À t4, le `RowVersion` du film a déjà changé (SQL Server le modifie à chaque mise à jour). L'`UPDATE` de B touche donc **0 ligne**,
et EF lève `DbUpdateConcurrencyException`.

**Comportement attendu quand l'exception est levée** (`RentalService.RentAsync`) :

1. l'exception est interceptée et journalisée (`LogWarning`) ;
2. **aucune** location n'est créée pour B, car la réservation du film est faite **avant** l'insertion de la location ;
3. B est redirigé vers la fiche du film avec le message métier « Ce film vient d'être loué par quelqu'un d'autre. » ;
4. pas de nouvel essai automatique : la bonne réponse métier est que le film n'est plus disponible.

Sur la page **Modifier un film**, la même exception recharge les valeurs actuelles et demande à l'administrateur de valider à nouveau.

On réserve le film **avant** de créer la location (alors que le sujet décrit l'ordre inverse) parce que c'est l'étape qui peut
entrer en conflit. Elle passe donc en premier. Une compensation (remettre `IsAvailable = true`) n'est nécessaire qu'en cas de panne
de la base location, ce qui est rare. Dans l'ordre inverse, chaque conflit obligerait à supprimer la location déjà insérée.

**Test réalisé** (utilisateurs réels, requêtes lancées au même instant) :

```
Film de test : The Matrix (id 1004), créé par l'admin

10 clients différents cliquent « Louer » au même instant :
  race0.1004@example.com       -> /Movie/Details/1004    ['Ce film est déjà loué.']
  race1.1004@example.com       -> /Movie/Details/1004    ['Ce film est déjà loué.']
  race2.1004@example.com       -> /Movie/Details/1004    ['Ce film est déjà loué.']
  race3.1004@example.com       -> /Movie/Details/1004    ['Ce film est déjà loué.']
  race4.1004@example.com       -> /Movie/Details/1004    ['Ce film est déjà loué.']
  race5.1004@example.com       -> /Movie/Details/1004    ['Ce film est déjà loué.']
  race6.1004@example.com       -> /Movie/Details/1004    ['Ce film est déjà loué.']
  race7.1004@example.com       -> /Movie/Details/1004    ['Ce film est déjà loué.']
  race8.1004@example.com       -> /Movie/Details/1004    ['Ce film est déjà loué.']
  race9.1004@example.com       -> /Rental/MesLocations   ['Location enregistrée.']

Locations réussies : 1 / 10
Id Name IsAvailable NbLocations
-- ---- ----------- -----------
1004 The Matrix 0 1

Deuxième série : 20 clients, 3 manches, un nouveau film par manche
  manche 1 (film 1005) : 13 x « Ce film est déjà loué. » ; 6 x « Ce film vient d'être loué par quelqu'un d'autre. » ; 1 x « Location enregistrée. »
  manche 2 (film 1006) : 13 x « Ce film est déjà loué. » ; 6 x « Ce film vient d'être loué par quelqu'un d'autre. » ; 1 x « Location enregistrée. »
  manche 3 (film 1007) : 9 x « Ce film est déjà loué. » ; 10 x « Ce film vient d'être loué par quelqu'un d'autre. » ; 1 x « Location enregistrée. »
Conflits interceptés (DbUpdateConcurrencyException) dans les logs : 22
Id Name IsAvailable NbLocations
-- ---- ----------- -----------
1005 Film concurrence 1-944 0 1
1006 Film concurrence 2-944 0 1
1007 Film concurrence 3-944 0 1
```

Dans le premier essai à 10 clients, les requêtes ne se sont pas chevauchées assez pour atteindre le conflit, et tous les perdants
ont été arrêtés par la vérification `IsAvailable`. Avec 20 clients sur 3 manches, **22 conflits** ont été interceptés par
`RowVersion`, et chaque film a été loué **exactement une fois**.


Le même test refait après avoir remis la protection : 1 seule location par film, et 6 clients reçoivent le message de conflit.

![avec `RowVersion`, un client perdant voit « Ce film vient d'être loué par quelqu'un d'autre. »](captures/Q10b-avec-rowversion-conflit-detecte.png)
*Capture : avec `RowVersion`, un client perdant voit « Ce film vient d'être loué par quelqu'un d'autre. »*

### Q11. Lire la location d'un autre client en changeant l'URL

**Avant correction** (commit `bbb2955`), `RentalController.Details(int id)` chargeait la location par son seul identifiant :

```
AVANT correction : Karim est connecté ; sa location a l'id 1005 ; celle de Sara a l'id 1004
GET /Rental/Details/1005 (la sienne)      -> HTTP 200 : 1005 Film Inception Genre Science-fiction Client Karim Test (karim.test@example.com) Loué le Thursday, December 10, 2026 12:12 PM Retour à mes locatio
GET /Rental/Details/1004 (celle de Sara)  -> HTTP 200 : 1004 Film Heat Genre Action Client Sara Test (sara.test@example.com) Loué le Thursday, December 10, 2026 12:12 PM Retour à mes locations © 2026 - Cine
```

Karim, connecté, lit la location de Sara (film, nom, e-mail, date) en remplaçant `1005` par `1004` dans l'URL.


![avant correction : Karim (connecté, voir la barre) ouvre `/Rental/Details/1004`, la location de Sara](captures/Q11a-avant-karim-lit-location-sara.png)
*Capture : avant correction : Karim (connecté, voir la barre) ouvre `/Rental/Details/1004`, la location de Sara*

**Nom de la vulnérabilité** : **IDOR** (*Insecure Direct Object Reference*), de la famille **Broken Access Control**,
n°1 du classement OWASP Top 10 (A01:2021). L'authentification est correcte (`[Authorize]`), mais **l'autorisation sur l'objet**
(cette location m'appartient-elle ?) manque.

**Correction** (commit `85d4d30`). Le contrôle de propriété est fait **dans le service**, au plus près des données :
toute nouvelle action qui réutilise le service en bénéficie automatiquement.

```csharp
public async Task<RentalDetailsVm?> GetDetailsForUserAsync(int rentalId, string userId, bool isAdmin)
{
    var customerId = isAdmin ? null : await _accounts.GetCustomerIdAsync(userId);
    if (!isAdmin && customerId is null) return null;

    var rental = await _rentals.Query().AsNoTracking()
        .Where(r => r.Id == rentalId && (isAdmin || r.CustomerId == customerId))   // filtre de propriété dans le SQL
        ...
}
```

Le même contrôle protège `POST /Rental/Rendre/{id}` (`ReturnForUserAsync`). On renvoie **404** et non 403, pour ne pas révéler
qu'une location existe avec cet identifiant.

```
APRÈS correction (contrôle de propriété dans RentalService.GetDetailsForUserAsync)
Karim, sa location           GET /Rental/Details/1005    -> HTTP 200 : 1005 Film Inception Genre Science-fiction Client Karim Test 
Karim, location de Sara      GET /Rental/Details/1004    -> HTTP 404
Admin, location de Sara      GET /Rental/Details/1004    -> HTTP 200 : 1004 Film Heat Genre Action Client Sara Test (sara.test@exam
Karim, id inexistant         GET /Rental/Details/999999  -> HTTP 404
Karim tente de rendre la location de Sara   -> 302 /Rental/MesLocations ['Location introuvable.']
```


![après correction : Karim tente de rendre la location de Sara, le service refuse (« Location introuvable. »). `GET /Rental/Details/1004` renvoie 404 sans contenu](captures/Q11b-apres-karim-rendre-location-sara-refuse.png)
*Capture : après correction : Karim tente de rendre la location de Sara, le service refuse (« Location introuvable. »). `GET /Rental/Details/1004` renvoie 404 sans contenu*

---

## Requêtes LINQ et SQL généré

Toutes les requêtes sont écrites en syntaxe méthode dans la couche Service (`MovieService`, `RentalService`).
Les repositories ne fournissent que l'accès aux données (`Query()`, `GetByIdAsync`, etc.).
La page **Requêtes LINQ** (`/Stats`, réservée à l'admin) appelle chacune d'elles et affiche le résultat.

| N° | Méthode | Opérateurs | SQL produit (extrait) |
|---|---|---|---|
| 1 | `MovieService.GetByGenreNameAsync(name)` | `Where`, `OrderBy` | `WHERE [g].[Name] = @genreName ORDER BY [m].[Name]` |
| 2 | `MovieService.GetAllSortedAsync()` | `OrderBy`, `ThenBy` | `ORDER BY [m].[Name], [g].[Name]` |
| 3 | `MovieService.GetByGenreIdAsync(id)` → `IMovieRepository.GetByGenreAsync` | `Where`, `Include` | `WHERE [m].[GenreId] = @genreId` |
| 4 | `MovieService.GetAvailableByGenrePagedAsync(...)` | `Where`, `OrderBy`, `Skip`, `Take`, `Count` | voir ci-dessous |
| 5 | `MovieService.GetMovieListAsync()` | `Select` vers `MovieListItemVm` | `SELECT [m].[Name], [g].[Name], [m].[IsAvailable]` |
| 6 | `MovieService.GetMovieCountByGenreAsync()` | `SelectMany`+`DefaultIfEmpty` (jointure externe), `GroupBy`, `Count`, `OrderByDescending` | `LEFT JOIN ... GROUP BY ... ORDER BY COUNT(...) DESC` |
| 7 | `MovieService.SearchAsync(keyword, genreId, onlyAvailable)` | `Where` enchaînés sur `IQueryable`, `ToLower().Contains` | `WHERE LOWER([m].[Name]) LIKE @k_contains ESCAPE N'\'` |
| 8 | `MovieService.CanDeleteGenreAsync(id)` | `Any`, `All` | `EXISTS (...)` / `NOT EXISTS (...)` |
| 9 | `RentalService.GetLastRentalsAsync(customerId, n)` | `OrderByDescending`, `Take` | `SELECT TOP(@p) ... ORDER BY [r].[RentedAt] DESC` |
| 10 | `RentalService.GetMostRentedMoviesAsync(top)` | `GroupBy`, `Count`, `OrderByDescending`, `Take` | `SELECT TOP(@p) [r].[MovieId], COUNT(*) ... GROUP BY` |
| 11 | `RentalService.GetNeverRentedMoviesAsync()` | `Distinct`, `Contains` (deux contextes) | `WHERE [m].[Id] NOT IN (@rentedIds1, ...)` |
| 12 | `RentalService.GetAverageRentalsPerCustomerAsync()` | `Select(c => c.Rentals.Count())`, `Average` | `SELECT AVG(...) ... OUTER APPLY (SELECT COUNT(*) ...)` |

Points notables :

- **n°6** compte aussi les genres **sans film** (Drame : 0). Un simple `GroupBy` sur `Movies` les aurait oubliés. La jointure externe
  `SelectMany(g => g.Movies.DefaultIfEmpty())` puis `Count(x => x.MovieId != null)` produit :
  ```sql
  SELECT [g].[Name], COUNT(CASE WHEN [m].[Id] IS NOT NULL THEN 1 END) AS [Count]
  FROM [Genres] AS [g]
  LEFT JOIN [Movies] AS [m] ON [g].[Id] = [m].[GenreId]
  GROUP BY [g].[Id], [g].[Name]
  ORDER BY COUNT(CASE WHEN [m].[Id] IS NOT NULL THEN 1 END) DESC, [g].[Name]
  ```
- **n°7** : chaque filtre n'est ajouté que s'il est renseigné (`if (...) query = query.Where(...)`). L'`IQueryable` reste différé,
  et seuls les filtres utiles apparaissent dans le SQL. `ToLower()` des deux côtés rend la recherche insensible à la casse,
  quelle que soit la collation. La liste des films (`/Movie`) utilise la même construction, avec tri et pagination.
- **n°8** : `Any` vérifie que le genre existe, `All(m => m.GenreId != id)` qu'aucun film ne l'utilise (traduit en `NOT EXISTS`).
  `GenreService.DeleteAsync` s'en sert pour refuser la suppression d'un genre non vide.
- **n°11** : deux contextes, donc deux requêtes : `SELECT DISTINCT [r].[MovieId] FROM [rental].[Rentals]`, puis le catalogue filtré par
  `NOT IN (...)` (`!rentedIds.Contains(m.Id)`). Une variante avec `Except` (`catalogIds.Except(rentedIds)`) donnerait le même
  résultat, mais en mémoire, et demanderait une 3ᵉ requête pour recharger les films.
- **n°12** : la moyenne inclut les clients sans location, et `AverageAsync(n => (double?)n) ?? 0` évite l'exception sur une table vide.
  EF calcule tout côté serveur :
  ```sql
  SELECT AVG([s].[value])
  FROM [rental].[Customers] AS [c]
  OUTER APPLY (SELECT CAST((SELECT COUNT(*) FROM [rental].[Rentals] AS [r]
                            WHERE [c].[Id] = [r].[CustomerId]) AS float) AS [value]) AS [s]
  ```

### Requête n°4 : SQL réel et place de la pagination

`GetAvailableByGenrePagedAsync(genreId, "name", page: 1, pageSize: 2)`. SQL obtenu avec `ToQueryString()` :

```sql
DECLARE @genreId uniqueIdentifier = '84ca0bcd-082c-49cb-aa77-ea2f1f5f8285';
DECLARE @p int = 0;
DECLARE @p2 int = 2;

SELECT [m0].[Id], [m0].[GenreId], [m0].[IsAvailable], [m0].[Name], [m0].[RowVersion], [g].[Id], [g].[Name]
FROM (
    SELECT [m].[Id], [m].[GenreId], [m].[IsAvailable], [m].[Name], [m].[RowVersion]
    FROM [Movies] AS [m]
    WHERE [m].[IsAvailable] = CAST(1 AS bit) AND [m].[GenreId] = @genreId
    ORDER BY [m].[Name]
    OFFSET @p ROWS FETCH NEXT @p2 ROWS ONLY          -- Skip((page-1)*pageSize).Take(pageSize)
) AS [m0]
INNER JOIN [Genres] AS [g] ON [m0].[GenreId] = [g].[Id]
ORDER BY [m0].[Name]
```

La pagination apparaît dans la **sous-requête**, sous la forme `OFFSET @p ROWS FETCH NEXT @p2 ROWS ONLY`
(`@p` = nombre de lignes sautées, `@p2` = taille de page). EF pagine d'abord les films, **puis** fait la jointure avec `Genres`
pour l'`Include`. La jointure ne porte donc que sur 2 lignes. Le total de lignes est obtenu par une requête séparée :
`SELECT COUNT(*) FROM [Movies] AS [m] WHERE [m].[IsAvailable] = CAST(1 AS bit) AND [m].[GenreId] = @genreId`.

### Version avec ToList() placé trop tôt

```csharp
var query = _movies.Query().AsNoTracking().Include(m => m.Genre);
var all = await query.ToListAsync();                       // ← exécution IMMÉDIATE ici
var filtered = all.Where(m => m.IsAvailable && m.GenreId == genreId).ToList();   // LINQ to Objects
var items = filtered.OrderBy(m => m.Name).Skip(...).Take(...).ToList();        // en mémoire
```

SQL envoyé :

```sql
SELECT [m].[Id], [m].[GenreId], [m].[IsAvailable], [m].[Name], [m].[RowVersion], [g].[Id], [g].[Name]
FROM [Movies] AS [m]
INNER JOIN [Genres] AS [g] ON [m].[GenreId] = [g].[Id]
```

**Ce qui change.** Tant qu'on compose un `IQueryable`, rien n'est exécuté : `Where`, `OrderBy`, `Skip` et `Take` ne font
qu'enrichir un arbre d'expressions (**exécution différée**). La requête part vers SQL Server au premier opérateur qui
matérialise le résultat (`ToListAsync`, `CountAsync`, `FirstOrDefaultAsync`, `foreach`…). Avec `ToList()` placé trop tôt,
l'exécution est **immédiate** et la requête ne contient ni `WHERE`, ni `ORDER BY`, ni `OFFSET/FETCH`. **Toute la table**
(et ses genres) est transférée et chargée en mémoire, puis filtrée, triée et paginée en C#. Le résultat affiché est identique,
mais le coût grandit avec la taille du catalogue au lieu de la taille d'une page, et la base ne peut plus utiliser ses index.
Les deux SQL s'affichent côte à côte sur la page `/Stats`.


![page `/Stats` : SQL de la requête n°4 (pagination `OFFSET … FETCH`) à côté de la version « ToList() trop tôt »](captures/I5-requete4-sql.png)
*Capture : page `/Stats` : SQL de la requête n°4 (pagination `OFFSET … FETCH`) à côté de la version « ToList() trop tôt »*

---

## Partie III : scénario déroulé

Trace HTTP du scénario complet, avec un nouvel utilisateur :

```
Partie III : déroulé du scénario (trace HTTP)

1. Anonyme ouvre le catalogue      : GET /Movie -> HTTP 200 ; films listés = 5 ; lien « Mes locations » présent = False
2. Anonyme tente /Rental/MesLocations : HTTP 302 -> http://localhost:5129/Identity/Account/Login?ReturnUrl=%2FRental%2FMesLocations
3. Inscription lina.121336@example.com (ville Bizerte) : HTTP 302 -> / ; connectée = True
   ligne dans Utilisateurs (admin)  : lina.121336@example.com Bizerte Customer #2035
4. Lina loue « Casablanca 121336 » (id 1008) : HTTP 302 -> /Rental/MesLocations ; ['Location enregistrée.'] ; Mes locations : Casablanca 121336 12/10/2026 12:13 PM D ; film disponible = False
5. Lina reloue le même film        : HTTP 302 -> /Movie/Details/1008 ; message : ['Vous louez déjà ce film.']
6. Lina tente Genre/Create          : GET -> HTTP 302 http://localhost:5129/Identity/Account/AccessDenied?ReturnUrl=%2FGenre%2FCreate ; POST direct -> HTTP 302
7. Admin crée le genre « Documentaire 121336 » : HTTP 302 -> /Genre ; ['Genre « Documentaire 121336 » créé.'] ; présent dans la liste = True
8. Admin ouvre Utilisateurs         : HTTP 200 ; 34 utilisateurs ; extrait :
     admin@cinema.local               Tunis
     karim.test@example.com           Sousse
     lina.121336@example.com          Bizerte
     race0.1004@example.com           Tunis
     lina.121336@example.com          Bizerte
```

| N° | Scénario | Résultat attendu | Obtenu |
|---|---|---|---|
| 1 | Anonyme ouvre le catalogue | liste affichée, pas de lien « Mes locations » | 200, liste affichée, lien absent |
| 2 | Anonyme tente `/Rental/MesLocations` | redirection vers la connexion | 302 vers `/Identity/Account/Login?ReturnUrl=…` |
| 3 | Inscription avec ville | utilisateur et client créés | utilisateur (ville Bizerte, rôle Customer) relié à un client |
| 4 | Client loue un film disponible | location créée, film indisponible | redirection vers Mes locations, film « Non » disponible |
| 5 | Même client loue le même film | refus avec message métier | « Vous louez déjà ce film. » |
| 6 | Client tente `Genre/Create` | accès refusé | 302 vers `/Identity/Account/AccessDenied` (GET et POST) |
| 7 | Admin crée un genre | succès | « Genre … créé. », présent dans la liste |
| 8 | Admin ouvre la liste des utilisateurs | e-mails et villes affichés | tableau e-mail, ville, rôles, client lié |


### Captures du scénario

Scénario rejoué avec une nouvelle cliente, Nour (ville Monastir), et un nouveau film, « Le Fabuleux Destin ».

![1. anonyme : catalogue affiché, pas de lien « Mes locations »](captures/III-1-anonyme-catalogue.png)
*Capture : 1. anonyme : catalogue affiché, pas de lien « Mes locations »*

![2. anonyme sur `/Rental/MesLocations` : redirection vers la page de connexion](captures/III-2-anonyme-redirige-login.png)
*Capture : 2. anonyme sur `/Rental/MesLocations` : redirection vers la page de connexion*

![3a. formulaire d'inscription avec le champ Ville](captures/III-3a-inscription-formulaire.png)
*Capture : 3a. formulaire d'inscription avec le champ Ville*

![3b. page Utilisateurs (admin), filtrée sur l'admin et la nouvelle cliente : ville Monastir, rôle Customer, client lié #3003](captures/III-3b-utilisateur-et-client-crees.png)
*Capture : 3b. page Utilisateurs (admin), filtrée sur l'admin et la nouvelle cliente : ville Monastir, rôle Customer, client lié #3003*

![4a. le film est disponible, bouton Louer](captures/III-4a-film-disponible.png)
*Capture : 4a. le film est disponible, bouton Louer*

![4b. location créée, redirection vers Mes locations](captures/III-4b-location-creee.png)
*Capture : 4b. location créée, redirection vers Mes locations*

![4c. le film est maintenant indisponible](captures/III-4c-film-indisponible.png)
*Capture : 4c. le film est maintenant indisponible*

![5. même cliente, même film : refus « Vous louez déjà ce film. »](captures/III-5-relocation-refusee.png)
*Capture : 5. même cliente, même film : refus « Vous louez déjà ce film. »*

![6. la cliente tente `/Genre/Create` : accès refusé](captures/III-6-client-acces-refuse.png)
*Capture : 6. la cliente tente `/Genre/Create` : accès refusé*

![7. l'admin crée le genre « Animation » : succès](captures/III-7-admin-cree-genre.png)
*Capture : 7. l'admin crée le genre « Animation » : succès*

![8. l'admin ouvre la liste des utilisateurs : e-mails et villes (comptes de test automatisés masqués)](captures/III-8-admin-utilisateurs.png)
*Capture : 8. l'admin ouvre la liste des utilisateurs : e-mails et villes (comptes de test automatisés masqués)*

---

## Ce qui n'a pas marché et comment je l'ai résolu

1. **InvalidOperationException à la résolution du repository générique (Q1).**
   *Cause* : `GenericRepository<T>` demandait un `DbContext` abstrait, jamais enregistré.
   *Solution* : exposer les deux contextes comme `DbContext` et choisir celui dont le modèle contient `T` (voir Q1).

2. **Requête n°6 non traduisible par EF Core (deux tentatives).**
   *Première version* : `GroupJoin` puis `SelectMany`/`GroupBy`, avec un tri sur un `record` construit par son constructeur
   (`new GenreMovieCountVm(...)` suivi de `OrderByDescending(v => v.MovieCount)`). EF ne sait pas « voir à l'intérieur »
   d'un objet construit par constructeur, et la requête échoue :
   ```
         System.InvalidOperationException: The LINQ expression 'DbSet<Genre>()
          .SelectMany(
              collectionSelector: g => DbSet<Movie>()
                  .Where(m => EF.Property<Guid?>(g, "Id") != null && object.Equals(
                      objA: (object)EF.Property<Guid?>(g, "Id"), 
                      objB: (object)EF.Property<Guid?>(m, "GenreId")))
                  .DefaultIfEmpty(), 
              resultSelector: (g, c) => new TransparentIdentifier<Genre, Movie>(
                  Outer = g, 
                  Inner = c
              ))
          .GroupBy(ti => new { 
              Id = ti.Outer.Id, 
              Name = ti.Outer.Name
           })
          .Select(g0 => new GenreMovieCountVm(
              g0.Key.Name, 
              g0
                  .AsQueryable()
                  .Count(e0 => (int?)e0.Inner.Id != null)
          ))
          .OrderByDescending(e1 => e1.MovieCount)' could not be translated. Either rewrite the query in a form that can be translated, or switch to client evaluation explicitly by inserting a call to 'AsEnumerable', 'AsAsyncEnumerable', 'ToList', or 'ToListAsync'. See https://go.microsoft.com/fwlink/?linkid=2101038 for more information.
   ```
   *Solution* : projeter vers un **type anonyme** (`new { grp.Key.Name, Count = ... }`), trier dessus (traduisible en SQL),
   puis construire le `record` après `ToListAsync()`. La jointure externe passe par la navigation
   `g.Movies.DefaultIfEmpty()`, plus lisible que `GroupJoin`.

3. **appsettings.json devenu invalide.** En ajoutant la chaîne `IdentityConnection`, un `\` de `(localdb)\\mssqllocaldb`
   a été perdu (échappement JSON incorrect `\m`). *Solution* : remettre `\\` et vérifier le fichier avec un parseur JSON.

4. **Premier test de concurrence (Q10) non concluant.** Avec 10 clients, 1 seule location réussissait, mais aucun conflit
   `RowVersion` n'était intercepté : les requêtes ne se chevauchaient pas assez, et la vérification `IsAvailable` suffisait.
   *Solution* : 20 clients synchronisés par une barrière, sur 3 manches. 22 conflits ont été interceptés, avec toujours une seule location par film.

5. **Alerte de sécurité NuGet.** `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.15 était signalé
   (vulnérabilité de gravité modérée, GHSA-47j5-f64q-w7xc). Passer seulement ce paquet en 10.0.16 provoquait l'erreur NU1605
   (rétrogradation de `Microsoft.EntityFrameworkCore`). *Solution* : aligner **tous** les paquets EF Core et Identity, ainsi que
   l'outil `dotnet-ef`, sur 10.0.16, puis vérifier qu'aucune migration n'était en attente pour les trois contextes.
   Il reste deux avertissements de faible gravité sur `NuGet.Packaging`/`NuGet.Protocol`, apportés par
   `Microsoft.VisualStudio.Web.CodeGeneration.Design`, qui ne sert qu'au scaffolding (pas à l'exécution).

6. **Le scaffolding Identity demande des outils supplémentaires.** Il a fallu installer l'outil local `dotnet-aspnet-codegenerator`
   (10.0.3) et le paquet `Microsoft.VisualStudio.Web.CodeGeneration.Design`, puis lancer
   `dotnet aspnet-codegenerator identity --dbContext Cinema.Data.AppIdentityDbContext --files "Account.Register;Account.Login;Account.Logout"`.

7. **Écart avec l'énoncé.** Le sujet dit de créer le client « dans le catalogue ». Depuis le TP3, `Customer` appartient au
   contexte de **location** (`RentalDbContext`). Le client est donc créé dans `CinemaRentalDb`, ce qui respecte la responsabilité de chaque contexte.

8. **LocalDB indisponible sous Linux** (hérité du TP2). SQL Server 2022 et MongoDB tournent dans Docker (`docker-compose.yml`),
   et `appsettings.Development.json` remplace les chaînes de connexion LocalDB.

---

## Historique des commits

- `b9b703a` TP4 partie I.1 : arborescence en couches (CatalogDbContext, dossier ViewModels)
- `e05aaa9` TP4 partie I.2 : repository générique, résolution du DbContext (Q1) et Unit of Work (Q2)
- `2ddad0b` TP4 parties I.3 à I.6 : repositories spécifiques, services, requêtes LINQ 1 à 12, historique sur deux contextes (Q3, Q4)
- `12453ad` TP4 partie I.7 : durées de vie, captive dependency reproduite (Q5)
- `93f4f8f` TP4 partie II.1 : Identity dans un contexte dédié (AppIdentityDbContext), ApplicationUser avec City, pages scaffoldées (Q6, Q7)
- `31cd3b9` TP4 parties II.2 et II.3 : client créé à l'inscription avec repli paresseux (Q8), rôles et compte admin seedés, mot de passe via User Secrets
- `7284d24` TP4 partie II.4 : règles d'autorisation (anonyme, client, admin), page Utilisateurs pour l'admin (Q9)
- `bbb2955` TP4 partie II.5 : louer un film (POST /Rental/Louer/{movieId}), Mes locations, concurrence par RowVersion (Q10), action Details encore vulnérable (Q11)
- `85d4d30` TP4 Q11 : correction de l'IDOR, contrôle de propriété dans RentalService (Details et Rendre)
- `f8dcb8b` TP4 : paquets EF Core et Identity en 10.0.16 (correctif de sécurité), titres chargés par projection

Plus le commit qui ajoute ce compte rendu.
