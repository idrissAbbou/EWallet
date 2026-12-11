using EWallet.Data;
using EWallet.Data.Repositories;
using EWallet.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var repositoryRoot = FindRepositoryRoot();
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    ContentRootPath = repositoryRoot
});

builder.Configuration.AddUserSecrets(typeof(ApplicationUser).Assembly, optional: true);

var connectionString = builder.Configuration.GetConnectionString("EWalletConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'EWalletConnection' was not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddIdentity<ApplicationUser, IdentityRole<int>>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.AddSingleton<SqlConnectionFactory>();
builder.Services.AddScoped<AccountRepository>();

using var host = builder.Build();
var connection = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connectionString);
Console.WriteLine($"Target database: {connection.DataSource} / {connection.InitialCatalog}");
Console.Write("Continue? Type 'yes' to seed the demo accounts: ");

if (!string.Equals(Console.ReadLine(), "yes", StringComparison.OrdinalIgnoreCase))
{
    Console.WriteLine("Seeding cancelled.");
    return;
}

var password = ReadPassword("Enter the shared demo password: ");
if (string.IsNullOrWhiteSpace(password))
    throw new InvalidOperationException("A password is required.");

using var scope = host.Services.CreateScope();
var services = scope.ServiceProvider;
var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
var roleManager = services.GetRequiredService<RoleManager<IdentityRole<int>>>();
var accountRepository = services.GetRequiredService<AccountRepository>();

await EnsureClientRoleAsync(roleManager);

var accounts = new[]
{
    new DemoAccount("Omar", "Taki", "Omar_taki@gmail.com", 5000m),
    new DemoAccount("Sara", "Mojahid", "Sara_mojahid@gmail.com", 5000m),
    new DemoAccount("Youssef", "Amrani", "Youssef_amrani@gmail.com", 5000m),
    new DemoAccount("Fatima", "Zahra", "Fatima_zahra@gmail.com", 7500m),
    new DemoAccount("Mehdi", "Alaoui", "Mehdi_alaoui@gmail.com", 3200m),
    new DemoAccount("Salma", "Bennani", "Salma_bennani@gmail.com", 6000m),
    new DemoAccount("Hamza", "Idrissi", "Hamza_idrissi@gmail.com", 4500m),
    new DemoAccount("Khadija", "Mansouri", "Khadija_mansouri@gmail.com", 8200m),
    new DemoAccount("Anas", "El Fassi", "Anas_elfassi@gmail.com", 2500m),
    new DemoAccount("Imane", "Chraibi", "Imane_chraibi@gmail.com", 9100m),
    new DemoAccount("Amine", "Tazi", "Amine_tazi@gmail.com", 3800m),
    new DemoAccount("Nour", "Berrada", "Nour_berrada@gmail.com", 5500m)
};

foreach (var demoAccount in accounts)
{
    var user = await userManager.FindByEmailAsync(demoAccount.Email);

    if (user is null)
    {
        user = new ApplicationUser
        {
            UserName = demoAccount.Email,
            Email = demoAccount.Email,
            EmailConfirmed = true,
            Nom = demoAccount.LastName,
            Prenom = demoAccount.FirstName,
            StatutUser = "Active",
            DateCreation = DateTime.UtcNow
        };

        var createResult = await userManager.CreateAsync(user, password);
        EnsureSucceeded(createResult, $"Creating {demoAccount.Email}");
        Console.WriteLine($"Created Identity user {demoAccount.Email}.");
    }
    else
    {
        Console.WriteLine($"Identity user {demoAccount.Email} already exists.");
    }

    if (!await userManager.IsInRoleAsync(user, "Client"))
    {
        var roleResult = await userManager.AddToRoleAsync(user, "Client");
        EnsureSucceeded(roleResult, $"Assigning Client role to {demoAccount.Email}");
    }

    var existingAccount = await accountRepository.GetByUserIdAsync(user.Id);
    if (existingAccount is not null)
    {
        Console.WriteLine(
            $"Wallet for {demoAccount.Email} already exists; its balance was left unchanged.");
        continue;
    }

    if (await accountRepository.ExistsForUserAsync(user.Id))
    {
        throw new InvalidOperationException(
            $"A closed wallet already exists for {demoAccount.Email}; refusing to create a duplicate.");
    }

    var accountId = await accountRepository.CreateAsync(user.Id, demoAccount.InitialBalance);
    Console.WriteLine(
        $"Created wallet {accountId} for {demoAccount.Email} with {demoAccount.InitialBalance:N2} MAD.");
}

static string FindRepositoryRoot()
{
    var directory = new DirectoryInfo(Environment.CurrentDirectory);

    while (directory is not null &&
           !File.Exists(Path.Combine(directory.FullName, "EWallet.csproj")))
    {
        directory = directory.Parent;
    }

    return directory?.FullName
        ?? throw new InvalidOperationException(
            "Run this tool from the EWallet repository or one of its subdirectories.");
}

static string ReadPassword(string prompt)
{
    Console.Write(prompt);
    var password = new System.Text.StringBuilder();

    while (true)
    {
        var key = Console.ReadKey(intercept: true);

        if (key.Key == ConsoleKey.Enter)
        {
            Console.WriteLine();
            return password.ToString();
        }

        if (key.Key == ConsoleKey.Backspace)
        {
            if (password.Length > 0)
            {
                password.Length--;
                Console.Write("\b \b");
            }

            continue;
        }

        if (!char.IsControl(key.KeyChar))
        {
            password.Append(key.KeyChar);
            Console.Write('*');
        }
    }
}

static async Task EnsureClientRoleAsync(RoleManager<IdentityRole<int>> roleManager)
{
    if (await roleManager.RoleExistsAsync("Client"))
        return;

    var result = await roleManager.CreateAsync(new IdentityRole<int>("Client"));
    EnsureSucceeded(result, "Creating Client role");
}

static void EnsureSucceeded(IdentityResult result, string operation)
{
    if (result.Succeeded)
        return;

    var errors = string.Join("; ", result.Errors.Select(error => error.Description));
    throw new InvalidOperationException($"{operation} failed: {errors}");
}

sealed record DemoAccount(
    string FirstName,
    string LastName,
    string Email,
    decimal InitialBalance);
