# Plateforme E-Wallet

## 1. Présentation du projet

E-Wallet est une plateforme de portefeuille électronique permettant aux utilisateurs de gérer leurs transactions financières, de suivre leurs budgets et de contrôler leurs dépenses.

La plateforme intègre un modèle de Machine Learning basé sur **XGBoost** pour détecter les transactions bancaires potentiellement frauduleuses.

## 2. Fonctionnalités

- Gestion des comptes utilisateurs.
- Gestion des portefeuilles électroniques.
- Gestion et suivi des transactions financières.
- Suivi du solde du portefeuille.
- Gestion des budgets personnels.
- Historique et suivi des dépenses.
- Détection des fraudes basée sur l'intelligence artificielle.

## 3. Technologies utilisées

| Composant | Technologie |
|---|---|
| Frontend | HTML, Tailwind CSS, Flowbite |
| Backend | ASP.NET Core MVC, ADO.NET |
| Base de données | Microsoft SQL Server |
| Intelligence artificielle / ML | Python, XGBoost |
| Gestion de versions | Git, GitHub |

## 4. Architecture

L'application repose sur une architecture client-serveur organisée en plusieurs couches :

- **Couche présentation :** ASP.NET Core MVC, Razor Views, Tailwind CSS et Flowbite.
- **Couche applicative :** Contrôleurs et services assurant la logique métier.
- **Couche d'accès aux données :** ADO.NET pour communiquer avec la base de données.
- **Couche données :** SQL Server pour stocker les utilisateurs, les portefeuilles et les transactions.
- **Couche IA :** Modèle XGBoost pour la détection des transactions frauduleuses.

```mermaid
flowchart TB
    USER["User / Browser"]

    subgraph WEB["ASP.NET Core MVC Application"]
        direction TB
        CTRL["Presentation Layer<br/>Controllers + Razor Views"]
        SERVICE["Business Layer<br/>Application Services"]
        REPO["Data Access Layer<br/>ADO.NET Repositories"]

        CTRL --> SERVICE
        SERVICE --> REPO
    end

    DB[("SQL Server<br/>EWallet<br/>Transactions + FraudReports")]

    subgraph AGENT["Agent IA (Python)"]
        direction TB
        FE["Feature Engineering<br/>(errorBalance, ...)"]
        MODEL["Modèle XGBoost<br/>Prediction + FraudScore"]
        SHAP["Explicabilité SHAP"]
        REPORT["Agent d'investigation<br/>Génération du rapport (AIReport)"]
        FE --> MODEL --> SHAP --> REPORT
    end

    USER <-->|HTTP / HTTPS| CTRL
    REPO <-->|"SQL : transactions + dernier rapport (OUTER APPLY)"| DB
    DB -->|"1. Lecture des transactions"| FE
    REPORT -->|"2. Écriture du rapport dans dbo.FraudReports"| DB
```

**Fonctionnement de la connexion entre l'application et l'agent IA :**

1. L'application ASP.NET Core MVC enregistre les transactions dans SQL Server (table `Transactions`, avec les soldes avant et après).
2. L'agent IA (Python) lit ces transactions dans la base, applique le *feature engineering*, puis le modèle **XGBoost** calcule la prédiction (`Prediction` : 1 = fraude, 0 = légitime) et le score (`FraudScore`).
3. **SHAP** explique la décision du modèle, et l'agent d'investigation rédige un rapport (`AIReport`) destiné à l'analyste.
4. L'agent écrit le résultat dans la table `dbo.FraudReports` (une ligne liée à `TransactionId`).
5. L'application relit ces résultats : pour chaque transaction, le Repository joint le **dernier rapport** avec un `OUTER APPLY`, et la vue Razor l'affiche. Une prédiction vide signifie que la transaction n'est pas encore analysée.

Les deux parties ne s'appellent donc pas directement : elles communiquent **uniquement par la base de données partagée**.


## 5 La conception

## 5.1. Conception  Uml

## 5.1.1 Diagramme de Cas d'Utilisation
Pour faciliter la lecture, le diagramme est présenté en deux parties : l'espace Client et l'espace Admin.

**a) Espace Client**

```mermaid
flowchart LR
    C(["👤 Client"])

    C --- UC1(["S'authentifier"])
    C --- UC6(["S'inscrire"])
    C --- UC2(["Gérer son profil"])
    C --- UC3(["Consulter son compte"])
    C --- UC4(["Consulter l'historique"])
    C --- UC7(["Effectuer une transaction"])

    UC3 -. "include" .-> UC5(["Consulter le solde"])

    UC7 -. "include" .-> UC8(["Vérifier le solde disponible"])
    UC7 -. "include" .-> UC9(["Classifier la transaction"])
    UC7 -. "include" .-> UC10(["Analyser le risque de fraude"])

    UC10 --- IA(["🤖 Système IA"])
```

**b) Espace Admin**

```mermaid
flowchart LR
    A(["👤 Admin"])

    A --- UC1(["S'authentifier"])
    A --- UC2(["Gérer son profil"])
    A --- UC11(["Gérer les comptes"])
    A --- UC12(["Gérer les utilisateurs"])
    A --- UC13(["Gérer les catégories"])
    A --- UC15(["Consulter les alertes de fraude"])
    A --- UC14(["Valider ou bloquer une transaction suspecte"])

    UC14 -. "extend" .-> UC15
```

## 5.1.1 Diagramme de Classe

```mermaid
classDiagram
    direction LR

    class ApplicationUser {
        -int Id
        -string UserName
        -string Email
        -string PasswordHash
        -string PhoneNumber
        +sAuthentifier() bool
        +modifierProfil() void
        +consulterCompte() Account
    }

    class Account {
        -int id_account
        -string numero_compte
        -string type_account
        -decimal solde
        -string devise
        -datetime date_creation
        -StatutCompte statut
        -bool is_deleted
        +consulterSolde() decimal
        +debiter(montant) void
        +crediter(montant) void
        +verifierSolde(montant) bool
    }

    class Categorie {
        -int id_categorie
        -string nom_categorie
        -string type_categorie
        -string description
        +classifier(transaction) void
    }

    class Transaction {
        -int id_transaction
        -string reference_transaction
        -decimal montant
        -decimal oldbalance_org
        -decimal newbalance_orig
        -decimal oldbalance_dest
        -decimal newbalance_dest
        -datetime date_transaction
        -datetime date_validation
        -string type_transaction
        -string description
        -StatutTransaction statut
        +effectuer() bool
        +annuler() void
        +consulterHistorique() List~Transaction~
    }

    class FraudReport {
        -long Id
        -string ModelName
        -byte Prediction
        -decimal FraudScore
        -decimal RawModelOutput
        -decimal Baseline
        -string ExplanationMethod
        -string ShapExplanationJson
        -string AIReport
        -datetime CreatedAt
        +analyser(transaction) decimal
        +decider() string
    }

    class StatutCompte {
        <<enumeration>>
        Active
        Blocked
        Closed
    }

    class StatutTransaction {
        <<enumeration>>
        Pending
        Completed
        Failed
        Cancelled
    }

    ApplicationUser "1" --> "0..1" Account : possède
    Account "1" --> "0..*" Transaction : "envoie (compte émetteur)"
    Account "1" --> "0..*" Transaction : "reçoit (compte destinataire)"
    Categorie "1" --> "0..*" Transaction : classifie
    Transaction "1" --> "0..*" FraudReport : génère
```


 ## 5.2. Conception de la base de données

La base de données repose principalement sur les entités suivantes :

FraudDetectionResults (_id_fraud_, score_risque, raison, date_detection, decision_IA, #id_transaction)  -- #id_transaction UNIQUE

## 5.2.1 Modèle Conceptuel de Données (MCD)

```mermaid
classDiagram
    direction LR

    class USER {
         Id
         UserName
         Email
         PasswordHash
         PhoneNumber
    }

    class ACCOUNT {
         id_account
         numero_compte
         type_account
         solde
         devise
         date_creation
         statut
         is_deleted
    }

    class TRANSACTION {
         id_transaction
         reference_transaction
         montant
         oldbalance_org
         newbalance_orig
         oldbalance_dest
         newbalance_dest
         date_transaction
         date_validation
         type_transaction
         description
         statut
    }

    class CATEGORIE {
         id_categorie
         nom_categorie
         type_categorie
         description
    }

    class FRAUDREPORT {
         Id
         ModelName
         Prediction
         FraudScore
         RawModelOutput
         Baseline
         ExplanationMethod
         ShapExplanationJson
         AIReport
         CreatedAt
    }

    %% Relations et cardinalités
    USER "0..1" -- "1,1" ACCOUNT : "Possède"
    ACCOUNT "1,1" -- "0..N" TRANSACTION : "Envoie"
    ACCOUNT "1,1" -- "0..N" TRANSACTION : "Reçoit"
    CATEGORIE "1,1" -- "0..N" TRANSACTION : "Classifie"
    TRANSACTION "1,1" -- "0..N" FRAUDREPORT : "Génère"
```

## 5.2.2 Modèle Logique de Données (MLD)
```mermaid
erDiagram
    ASPNETUSERS {
        int Id PK
        string UserName
        string Email
        string PasswordHash
        string PhoneNumber
    }

    ACCOUNTS {
        int id_account PK
        string numero_compte
        string type_account
        decimal solde
        string devise
        datetime date_creation
        string statut
        boolean is_deleted
        int id_user FK
    }

    CATEGORIES {
        int id_categorie PK
        string nom_categorie
        string type_categorie
        string description
    }

    TRANSACTIONS {
        int id_transaction PK
        string reference_transaction
        decimal montant
        decimal oldbalance_org
        decimal newbalance_orig
        decimal oldbalance_dest
        decimal newbalance_dest
        datetime date_transaction
        datetime date_validation
        string type_transaction
        string description
        string statut
        int id_compte_emetteur FK
        int id_compte_destinataire FK
        int id_categorie FK
    }

    FRAUDREPORTS {
        long Id PK
        string ModelName
        int Prediction
        decimal FraudScore
        decimal RawModelOutput
        decimal Baseline
        string ExplanationMethod
        string ShapExplanationJson
        string AIReport
        datetime CreatedAt
        int TransactionId FK
    }

    ASPNETUSERS ||--o| ACCOUNTS : "possède"
    ACCOUNTS ||--o{ TRANSACTIONS : "envoie"
    ACCOUNTS ||--o{ TRANSACTIONS : "reçoit"
    CATEGORIES ||--o{ TRANSACTIONS : "classifie"
    TRANSACTIONS ||--o{ FRAUDREPORTS : "génère"
```


## 5.2.3 Modèle physique de données (MPD)

```sql
-- =============================================
-- MPD - WalletDB (SQL Server)
-- =============================================
CREATE DATABASE WalletDB;
GO
USE WalletDB;
GO

-- ---------------------------------------------
-- Table USERS
-- ---------------------------------------------
CREATE TABLE Users (
    id_user         INT IDENTITY(1,1) NOT NULL,
    nom             NVARCHAR(100)  NOT NULL,
    prenom          NVARCHAR(100)  NOT NULL,
    email           NVARCHAR(150)  NOT NULL,
    mot_de_passe    NVARCHAR(255)  NOT NULL,
    telephone       NVARCHAR(20)   NULL,
    role            NVARCHAR(10)   NOT NULL DEFAULT 'Client',
    CONSTRAINT PK_Users PRIMARY KEY (id_user),
    CONSTRAINT UQ_Users_Email UNIQUE (email),
    CONSTRAINT CK_Users_Role CHECK (role IN ('Client', 'Admin'))
);
GO

-- ---------------------------------------------
-- Table ACCOUNTS
-- ---------------------------------------------
CREATE TABLE Accounts (
    id_account      INT IDENTITY(1,1) NOT NULL,
    numero_compte   NVARCHAR(30)   NOT NULL,
    type_account    NVARCHAR(50)   NOT NULL,
    solde           DECIMAL(18,2)  NOT NULL DEFAULT 0,
    date_creation   DATE           NOT NULL DEFAULT CAST(GETDATE() AS DATE),
    statut          NVARCHAR(20)   NOT NULL DEFAULT 'Actif',
    devise          CHAR(3)        NOT NULL DEFAULT 'MAD',
    id_user         INT            NOT NULL,
    CONSTRAINT PK_Accounts PRIMARY KEY (id_account),
    CONSTRAINT UQ_Accounts_Numero UNIQUE (numero_compte),
    CONSTRAINT FK_Accounts_Users FOREIGN KEY (id_user)
        REFERENCES Users(id_user)
        ON DELETE CASCADE
 CHECK (statut IN ('Actif', 'Inactif', 'Bloque'))
);
GO

-- ---------------------------------------------
-- Table CATEGORIES
-- ---------------------------------------------
CREATE TABLE Categories (
    id_categorie    INT IDENTITY(1,1) NOT NULL,
    nom_categorie   NVARCHAR(100)  NOT NULL,
    type_categorie  NVARCHAR(50)   NOT NULL,
    description     NVARCHAR(255)  NULL,
    CONSTRAINT PK_Categories PRIMARY KEY (id_categorie)
    CHECK (type_categorie IN ('Depense', 'Revenu'))
);
GO

-- ---------------------------------------------
-- Table TRANSACTIONS
-- ---------------------------------------------
CREATE TABLE Transactions (
    id_transaction          INT IDENTITY(1,1) NOT NULL,
    montant                 DECIMAL(18,2)  NOT NULL,
    date_transaction        DATETIME       NOT NULL DEFAULT GETDATE(),
    type_transaction        NVARCHAR(50)   NOT NULL,
    description             NVARCHAR(255)  NULL,
    statut                  NVARCHAR(10)   NOT NULL,
    id_account_emetteur     INT            NOT NULL,
    id_account_destinataire INT            NOT NULL,
    id_categorie            INT            NOT NULL,
    CONSTRAINT PK_Transactions PRIMARY KEY (id_transaction),
    CONSTRAINT CK_Transactions_Montant CHECK (montant > 0),
    CONSTRAINT CK_Transactions_Statut CHECK (statut IN ('Depense', 'Revenu')),
    CONSTRAINT CK_Transactions_Comptes CHECK (id_account_emetteur <> id_account_destinataire),
    -- NO ACTION pour eviter les "multiple cascade paths" sur Accounts
    CONSTRAINT FK_Transactions_Emetteur FOREIGN KEY (id_account_emetteur)
        REFERENCES Accounts(id_account),
    CONSTRAINT FK_Transactions_Destinataire FOREIGN KEY (id_account_destinataire)
        REFERENCES Accounts(id_account),
    CONSTRAINT FK_Transactions_Categories FOREIGN KEY (id_categorie)
        REFERENCES Categories(id_categorie)

);
GO

-- ---------------------------------------------
-- Table FRAUDDETECTION
-- ---------------------------------------------
CREATE TABLE FraudDetection (
    id_fraude       INT IDENTITY(1,1) NOT NULL,
    score_risque    DECIMAL(5,2)   NOT NULL,
    raison          NVARCHAR(255)  NULL,
    date_detection  DATETIME       NOT NULL DEFAULT GETDATE(),
    decision_ia     boolean   NOT NULL,
    id_transaction  INT            NOT NULL,
    CONSTRAINT PK_FraudDetection PRIMARY KEY (id_fraude),
    CONSTRAINT UQ_FraudDetection_Transaction UNIQUE (id_transaction),
    CONSTRAINT CK_FraudDetection_Score CHECK (score_risque BETWEEN 0 AND 100),
    CONSTRAINT FK_FraudDetection_Transactions FOREIGN KEY (id_transaction)
        REFERENCES Transactions(id_transaction)
        ON DELETE CASCADE
);
GO

-- ---------------------------------------------
-- Index pour les performances
-- ---------------------------------------------
CREATE INDEX IX_Accounts_User ON Accounts(id_user);
CREATE INDEX IX_Transactions_Emetteur ON Transactions(id_account_emetteur);
CREATE INDEX IX_Transactions_Destinataire ON Transactions(id_account_destinataire);
CREATE INDEX IX_Transactions_Categorie ON Transactions(id_categorie);
CREATE INDEX IX_Transactions_Date ON Transactions(date_transaction);
GO
```


## 6. Prérequis

- .NET SDK
- Microsoft SQL Server
- SQL Server Management Studio (SSMS)
- Git
- Python (pour le composant Machine Learning)

## 7. Installation

Cloner le dépôt Git :

```bash
git clone git@github.com:idrissAbbou/e_wallet.git
cd e_wallet
```

Restaurer les dépendances du projet :

```bash
dotnet restore
npm install
```

## 8. Configuration

Les éléments suivants doivent être configurés avant le lancement de l'application :

- **Connexion à la base de données :** Configurer la chaîne de connexion SQL Server.
- **Variables d'environnement :** Configurer les paramètres sensibles de l'application.
- **Modèle IA :** Configurer l'intégration du modèle XGBoost.
- **Services externes :** Configurer les éventuelles API nécessaires.

Les identifiants de connexion et les clés API ne doivent pas être publiés dans le dépôt Git.

## 9. Exécution de l'application

Lancer l'application avec la commande suivante :

```bash
dotnet run
```

Accéder ensuite à l'URL locale affichée dans le terminal.

## 10. Structure du projet


```mermaid
mindmap
  root((e_wallet))
    Controllers
      AccountController
      AdminController
      BudgetsController
      CategoriesController
      DashboardController
      HomeController
      TransactionsController
      WalletsController
    Data
      Database
        DbConnectionFactory
      Interfaces
        IUserRepository
        IAccountRepository
        ITransactionRepository
        IFraudReportRepository
      Repositories
        DatabaseRepository
        UserRepository
        AccountRepository
        TransactionRepository
        FraudReportRepository
    Database/Scripts
      001_CreateDatabase.sql
      002_CreateTables.sql
      004_AddConstraintes.sql
      004_CreateIndexes.sql
      005_dataSeed.sql
      006_MigrateFraudReports.sql
      007_AccountsSoftDelete.sql
      008_AccountsIdentityFK.sql
      CheckScripts.sql
    FraudAgent
      feature_engineering.py
      train_model.py
      model.pkl
      explain_shap.py
      agent.py
      db.py
      requirements.txt
    Models
      Entities
        ApplicationUser
        Account
        Transaction
        Categorie
        FraudReport
      ErrorViewModel
    Views
      Account
      Admin
      Budgets
      Categories
      Dashboard
      Home
      Shared
      Transactions
      Wallets
    wwwroot
      css
        site.css
        tailwind.css
      js
        site.js
      lib
      favicon.ico
    docs
      DIAGRAMMES.md
    Fichiers racine
      Program.cs
      appsettings.json
      e_wallet.csproj
      package.json
      tailwind.config.js
      postcss.config.js
      README.md
      .gitignore
```


### Dossiers et fichiers importants

- **`Data/`** contient l'accès aux données : création des connexions SQL Server, interfaces de dépôt et implémentations des dépôts.
- **`Database/Scripts/`** contient les scripts SQL de création de la base et des tables, les contraintes, les index, les données de test et les scripts de vérification.
- **`Views/Shared/`** regroupe les layouts utilisateur, administrateur et authentification, ainsi que les partial views partagées.
- **`wwwroot/css/tailwind.css`** est la source CSS. La commande `npm run build:css` génère **`wwwroot/css/site.css`**, utilisé par les pages.
- **`wwwroot/js/site.js`** gère les interactions communes de thème et de menu responsive.
- **`Program.cs`** configure les services et le routage MVC. **`e_wallet.csproj`** définit le projet .NET et ses dépendances.
- **`appsettings.json`** et **`appsettings.Development.json`** contiennent la configuration de l'application. Ne stockez pas de mots de passe ni d'autres secrets dans les fichiers suivis par Git.
- **`package.json`**, **`package-lock.json`**, **`tailwind.config.js`** et **`postcss.config.js`** définissent l'outillage de génération CSS.
- Les dossiers **`bin/`**, **`obj/`** et **`node_modules/`** sont des dossiers générés ou restaurés et ne font pas partie des sources à modifier manuellement.

## 11. Utilisation

La plateforme permettra aux utilisateurs de gérer leurs portefeuilles électroniques, d'effectuer et de consulter leurs transactions financières, de suivre leurs dépenses et leurs budgets, ainsi que de recevoir des alertes en cas de détection de transactions potentiellement frauduleuses.

## 12. Membres de l'équipe

| Nom | Rôle |
|---|---|
| Achraf Bayh | Développement |
| Chaymae El Azhari | Développement |
| Amale Assay | Développement |
| Idriss Abbou | Développement |
