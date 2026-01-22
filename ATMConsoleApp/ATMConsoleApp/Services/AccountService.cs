using System;
using System.Collections.Generic;
using System.Linq;
using ATMConsoleApp.Models;

namespace ATMConsoleApp.Services
{
    public class AccountService
    {
        private readonly IFileService _fileService;
        private readonly string _usersPath;
        private readonly string _loansPath;
        private readonly TransactionService _transactionService;

        private List<BaseUser> _users = new List<BaseUser>(); 
        private List<LoanRequest> _loans = new List<LoanRequest>();

        public AccountService(IFileService fileService, string usersPath, string loansPath, TransactionService transactionService)
        {
            _fileService = fileService;
            _usersPath = usersPath;
            _loansPath = loansPath;
            _transactionService = transactionService;
        }

        public void InitializeStorage(string dataDir)
        {
            if (!System.IO.Directory.Exists(dataDir))
                System.IO.Directory.CreateDirectory(dataDir);

            _fileService.EnsureFileExists(_usersPath);
            _fileService.EnsureFileExists(_loansPath);
        }


        public void LoadUsers()
        {
            var records = _fileService.LoadList<UserRecord>(_usersPath);

            _users = new List<BaseUser>();
            foreach (var r in records) 
            {
                if (r.Role == "Admin")
                    _users.Add(new Admin(r.Username, r.PinHash, r.Balance) { Id = r.Id, CreatedAt = r.CreatedAt });
                else
                    _users.Add(new User(r.Username, r.PinHash, r.Balance) { Id = r.Id, CreatedAt = r.CreatedAt });
            }
        }

        public bool SaveUsers()
        {
            var records = new List<UserRecord>();
            foreach (var u in _users)
            {
                records.Add(new UserRecord
                {
                    Id = u.Id,
                    Username = u.Username,
                    PinHash = u.PinHash,
                    Balance = u.Balance,
                    Role = u.IsAdmin ? "Admin" : "User",
                    CreatedAt = u.CreatedAt
                });
            }

            return _fileService.SaveList(_usersPath, records);
        }

        public void EnsureDefaultAdminExists()
        {
            if (_users.Count == 0)
            {
                string hash = AuthService.HashPin("0000");
                _users.Add(new Admin("admin", hash, 0m));
                SaveUsers();
            }
        }

        public BaseUser? FindUser(string? username)
        {
            if (string.IsNullOrWhiteSpace(username)) return null;

            return _users.FirstOrDefault(u =>
                u.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
        }

        public bool UserExists(string? username) => FindUser(username) != null;

        public List<BaseUser> GetAllUsers() => _users;


        public decimal CheckBalance(string username)
        {
            var user = FindUser(username);
            return user?.Balance ?? 0m;
        }

        public bool Deposit(string username, decimal amount)
        {
            if (amount <= 0) return false;

            var user = FindUser(username);
            if (user == null) return false;

            user.Balance += amount;
            SaveUsers();                          
            _transactionService.AddTransaction(username, "Deposit", amount, user.Balance);

            return true;
        }

        public bool Withdraw(string username, decimal amount)
        {
            if (amount <= 0) return false;

            var user = FindUser(username);
            if (user == null) return false;

            if (user.Balance - amount < 0) return false;

            user.Balance -= amount;
            SaveUsers();
            _transactionService.AddTransaction(username, "Withdraw", amount, user.Balance);

            return true;
        }


        public bool DeleteUser(string? username)
        {
            if (string.IsNullOrWhiteSpace(username)) return false;

            var user = FindUser(username);
            if (user == null) return false;


            if (user.IsAdmin && user.Username.Equals("admin", StringComparison.OrdinalIgnoreCase))
                return false;

            _users.Remove(user);
            SaveUsers();


            _transactionService.RemoveUserTransactions(user.Username);

            _loans.RemoveAll(l => l.Username.Equals(user.Username, StringComparison.OrdinalIgnoreCase));
            SaveLoans();

            return true;
        }


        public void LoadLoans()
        {
            _loans = _fileService.LoadList<LoanRequest>(_loansPath);
        }

        public bool SaveLoans()
        {
            return _fileService.SaveList(_loansPath, _loans);
        }

        public bool RequestLoan(string username, decimal amount)
        {
            if (amount <= 0) return false;

            var user = FindUser(username);
            if (user == null) return false;

            _loans.Add(new LoanRequest
            {
                Username = user.Username,
                Amount = amount,
                Status = "Pending",
                RequestedAt = DateTime.Now
            });

            return SaveLoans();
        }

        public List<LoanRequest> GetPendingLoans()
        {
            return _loans
                .Where(l => l.Status == "Pending")
                .OrderBy(l => l.RequestedAt)
                .ToList();
        }

        public bool ApproveLoan(Guid loanId, string adminUsername)
        {
            var loan = _loans.FirstOrDefault(l => l.Id == loanId);
            if (loan == null || loan.Status != "Pending") return false;

            var user = FindUser(loan.Username);
            if (user == null) return false;

            user.Balance += loan.Amount;
            SaveUsers();

            loan.Status = "Approved";
            loan.DecidedBy = adminUsername;
            loan.DecidedAt = DateTime.Now;
            SaveLoans();

            _transactionService.AddTransaction(user.Username, "LoanApproved", loan.Amount, user.Balance, $"Approved by {adminUsername}");
            return true;
        }

        public bool RejectLoan(Guid loanId, string adminUsername)
        {
            var loan = _loans.FirstOrDefault(l => l.Id == loanId);
            if (loan == null || loan.Status != "Pending") return false;

            loan.Status = "Rejected";
            loan.DecidedBy = adminUsername;
            loan.DecidedAt = DateTime.Now;

            return SaveLoans();
        }


        private class UserRecord
        {
            public Guid Id { get; set; }
            public string Username { get; set; } = "";
            public string PinHash { get; set; } = "";
            public decimal Balance { get; set; }
            public string Role { get; set; } = "User";
            public DateTime CreatedAt { get; set; }
        }
    }
}
