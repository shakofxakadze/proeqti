using System;
using ATMConsoleApp.Models;
using ATMConsoleApp.Services;

namespace ATMConsoleApp
{
    internal class jProgram
    {
        static void Main(string[] args)
        {

            string dataDir = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "Data");
            string usersPath = System.IO.Path.Combine(dataDir, "users.json");
            string transactionsPath = System.IO.Path.Combine(dataDir, "transactions.json");
            string loansPath = System.IO.Path.Combine(dataDir, "loans.json");

            IFileService fileService = new JsonFileService();
            var transactionService = new TransactionService(fileService, transactionsPath);
            var accountService = new AccountService(fileService, usersPath, loansPath, transactionService);
            var authService = new AuthService(accountService);

            accountService.InitializeStorage(dataDir);
            accountService.LoadUsers();
            transactionService.LoadTransactions();
            accountService.LoadLoans();

            accountService.EnsureDefaultAdminExists();

            ShowMainMenu(authService, accountService, transactionService);
        }

        static void ShowMainMenu(AuthService authService, AccountService accountService, TransactionService transactionService)
        {
            bool exit = false;

            while (!exit)
            {
                Console.Clear();
                Console.WriteLine("----------------");
                Console.WriteLine("ATM Console App");
                Console.WriteLine("----------------");
                Console.WriteLine("1) Register");
                Console.WriteLine("2) Login");
                Console.WriteLine("0) Exit");
                Console.Write("Choose: ");

                string? choice = Console.ReadLine();

                switch (choice)
                {
                    case "1":
                        RegisterFlow(authService);
                        break;

                    case "2":
                        LoginFlow(authService, accountService, transactionService);
                        break;

                    case "0":
                        exit = true;
                        break;

                    default:
                        Console.WriteLine("Invalid choice. Press Enter...");
                        Console.ReadLine();
                        break;
                }
            }
        }

        static void RegisterFlow(AuthService authService)
        {
            Console.Clear();
            Console.WriteLine("----------------");
            Console.WriteLine("Register");
            Console.WriteLine("----------------");

            Console.Write("Username: ");
            string? username = Console.ReadLine();

            string pin = ReadValidPin("PIN (4 digits): ");
            decimal initialBalance = ReadValidAmount("Initial balance (>=0): ", allowZero: true);

            bool success = authService.Register(username, pin, initialBalance);

            Console.WriteLine(success ? "✅ Registered successfully!" : "❌ Registration failed (username exists or invalid).");
            Console.WriteLine("Press Enter...");
            Console.ReadLine();
        }

        static void LoginFlow(AuthService authService, AccountService accountService, TransactionService transactionService)
        {
            Console.Clear();
            Console.WriteLine("----------------");
            Console.WriteLine("Login");
            Console.WriteLine("----------------");


            Console.Write("Username: ");
            string? username = Console.ReadLine();
            string pin = ReadValidPin("PIN (4 digits): ");

            BaseUser? user = authService.Login(username, pin);

            if (user == null)
            {
                Console.WriteLine("❌ Wrong credentials.");
                Console.WriteLine("Press Enter...");
                Console.ReadLine();
                return;
            }

            if (user.IsAdmin)
                ShowAdminMenu((User)user, accountService, transactionService);
            else
                ShowUserMenu((User)user, accountService, transactionService);
        }

        static void ShowUserMenu(User user, AccountService accountService, TransactionService transactionService)
        {
            bool logout = false;

            while (!logout)
            {
                Console.Clear();
                Console.WriteLine($"Logged in as: {user.Username} ({user.RoleName})");
                Console.WriteLine("1) Check Balance");
                Console.WriteLine("2) Deposit");
                Console.WriteLine("3) Withdraw");
                Console.WriteLine("4) Transaction History");
                Console.WriteLine("5) Loan Request");
                Console.WriteLine("0) Logout");
                Console.Write("Choose: ");

                string? choice = Console.ReadLine();

                switch (choice)
                {
                    case "1":
                        Console.WriteLine($"Balance: {accountService.CheckBalance(user.Username):0.00}");
                        Pause();
                        break;

                    case "2":
                        decimal dep = ReadValidAmount("Deposit amount: ");
                        bool depOk = accountService.Deposit(user.Username, dep);

                        Console.WriteLine(depOk ? "✅ Deposit successful." : "❌ Deposit failed.");
                        Pause();
                        break;

                    case "3":
                        decimal w = ReadValidAmount("Withdraw amount: ");
                        bool wOk = accountService.Withdraw(user.Username, w);

                        Console.WriteLine(wOk ? "✅ Withdraw successful." : "❌ Withdraw failed (insufficient funds or error).");
                        Pause();
                        break;

                    case "4":
                        int n = ReadValidInt("How many last transactions to show? (e.g., 5): ", min: 1, max: 100);
                        var list = transactionService.GetLastTransactions(user.Username, n);
                        Console.WriteLine("Transactions");


                        foreach (var t in list)
                        {
                            Console.WriteLine($"{t.Timestamp:yyyy-MM-dd HH:mm} | {t.Type} | {t.Amount:0.00} | BalAfter: {t.BalanceAfter:0.00}");
                        }

                        if (list.Count == 0) Console.WriteLine("(No transactions)");
                        Pause();
                        break;

                    case "5":
                        decimal loanAmount = ReadValidAmount("Loan amount: ");
                        bool reqOk = accountService.RequestLoan(user.Username, loanAmount);
                        Console.WriteLine(reqOk ? "✅ Loan request created (Pending)." : "❌ Loan request failed.");
                        Pause();
                        break;

                    case "0":
                        logout = true;
                        break;

                    default:
                        Console.WriteLine("Invalid choice.");
                        Pause();
                        break;
                }
            }
        }

        
        static void ShowAdminMenu(User admin, AccountService accountService, TransactionService transactionService)
        {
            bool logout = false;

            while (!logout)
            {
                Console.Clear();
                Console.WriteLine($"Logged in as: {admin.Username} ({admin.RoleName})");
                Console.WriteLine("1) View All Users");
                Console.WriteLine("2) Delete User (DELETE requirement)");
                Console.WriteLine("3) View Pending Loans");
                Console.WriteLine("4) Approve Loan");
                Console.WriteLine("5) Reject Loan");
                Console.WriteLine("6) Clear ALL Transaction Logs (DELETE)");
                Console.WriteLine("0) Logout");
                Console.Write("Choose: ");

                string? choice = Console.ReadLine();

                switch (choice)
                {
                    case "1":
                        Console.WriteLine("Users");
                        foreach (var u in accountService.GetAllUsers())
                        {
                            Console.WriteLine($"{u.Username} | Role: {u.RoleName} | Balance: {u.Balance:0.00}");
                        }
                        Pause();
                        break;

                    case "2":
                        Console.Write("Username to delete: ");
                        string? unameDel = Console.ReadLine();
                        bool delOk = accountService.DeleteUser(unameDel);

                        Console.WriteLine(delOk ? "✅ User deleted." : "❌ Delete failed (not found / can't delete default admin).");
                        Pause();
                        break;

                    case "3":
                        Console.WriteLine("Pending Loans");
                        var pending = accountService.GetPendingLoans();
                        foreach (var l in pending)
                        {
                            Console.WriteLine($"ID: {l.Id} | User: {l.Username} | Amount: {l.Amount:0.00} | Status: {l.Status} | {l.RequestedAt:yyyy-MM-dd HH:mm}");
                        }
                        if (pending.Count == 0) Console.WriteLine("(No pending loans)");
                        Pause();
                        break;

                    case "4":
                        Guid approveId = ReadValidGuid("Loan ID to approve: ");
                        bool appOk = accountService.ApproveLoan(approveId, admin.Username);
                        Console.WriteLine(appOk ? "✅ Loan approved." : "❌ Approve failed.");
                        Pause();
                        break;

                    case "5":
                        Guid rejectId = ReadValidGuid("Loan ID to reject: ");
                        bool rejOk = accountService.RejectLoan(rejectId, admin.Username);
                        Console.WriteLine(rejOk ? "✅ Loan rejected." : "❌ Reject failed.");
                        Pause();
                        break;

                    case "6":
                        bool clearOk = transactionService.ClearAllTransactions();
                        Console.WriteLine(clearOk ? "✅ All transaction logs cleared." : "❌ Clear failed.");
                        Pause();
                        break;

                    case "0":
                        logout = true;
                        break;

                    default:
                        Console.WriteLine("Invalid choice.");
                        Pause();
                        break;
                }
            }
        }

        
        static string ReadValidPin(string label)
        {
            while (true)
            {
                Console.Write(label);
                string? pin = Console.ReadLine();

                if (AuthService.ValidatePin(pin))
                    return pin!;

                Console.WriteLine("❌ PIN must be exactly 4 digits. Try again.");
            }
        }

        static decimal ReadValidAmount(string label, bool allowZero = false)
        {
            while (true)
            {
                Console.Write(label);
                string? input = Console.ReadLine();

                if (decimal.TryParse(input, out decimal amount))
                {
                    if (amount > 0 || (allowZero && amount >= 0))
                        return amount;
                }

                Console.WriteLine(allowZero
                    ? "❌ Amount must be a valid number and >= 0."
                    : "❌ Amount must be a valid positive number.");
            }
        }

        static int ReadValidInt(string label, int min, int max)
        {
            while (true)
            {
                Console.Write(label);
                string? input = Console.ReadLine();

                if (int.TryParse(input, out int n) && n >= min && n <= max)
                    return n;

                Console.WriteLine($"❌ Enter integer between {min} and {max}.");
            }
        }

        static Guid ReadValidGuid(string label)
        {
            while (true)
            {
                Console.Write(label);
                string? input = Console.ReadLine();

                if (Guid.TryParse(input, out Guid id))
                    return id;

                Console.WriteLine("❌ Invalid GUID format.");
            }
        }

        static void Pause()
        {
            Console.WriteLine("Press Enter...");
            Console.ReadLine();
        }
    }
}
