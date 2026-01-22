using System;
using System.Collections.Generic;
using System.Linq;
using ATMConsoleApp.Models;

namespace ATMConsoleApp.Services
{
    public class TransactionService
    {
        private readonly IFileService _fileService;
        private readonly string _transactionsPath;


        private List<Transaction> _transactions = new List<Transaction>();

        public TransactionService(IFileService fileService, string transactionsPath)
        {
            _fileService = fileService;
            _transactionsPath = transactionsPath;
        }

        public void LoadTransactions()
        {
            _transactions = _fileService.LoadList<Transaction>(_transactionsPath);
        }

        public bool SaveTransactions()
        {
            return _fileService.SaveList(_transactionsPath, _transactions);
        }

        public void AddTransaction(string username, string type, decimal amount, decimal balanceAfter, string description = "")
        {
            var t = new Transaction
            {
                Username = username,
                Type = type,
                Amount = amount,
                BalanceAfter = balanceAfter,
                Timestamp = DateTime.Now,
                Description = description
            };

            _transactions.Add(t);
            SaveTransactions();
        }

        public List<Transaction> GetLastTransactions(string username, int n)
        {
            return _transactions
                .Where(t => t.Username.Equals(username, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(t => t.Timestamp)
                .Take(n)
                .ToList();
        }

        public void RemoveUserTransactions(string username)
        {
            _transactions.RemoveAll(t => t.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
            SaveTransactions();
        }

        public bool ClearAllTransactions()
        {
            _transactions = new List<Transaction>();
            return SaveTransactions();
        }
    }
}
