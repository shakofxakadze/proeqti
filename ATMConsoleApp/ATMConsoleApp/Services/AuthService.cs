using System;
using System.Security.Cryptography;
using System.Text;
using ATMConsoleApp.Models;

namespace ATMConsoleApp.Services
{
    public class AuthService
    {
        private readonly AccountService _accountService;

        public AuthService(AccountService accountService)
        {
            _accountService = accountService;
        }


        public bool Register(string? username, string pin, decimal initialBalance)
        {
            if (string.IsNullOrWhiteSpace(username)) return false;
            username = username.Trim();

            if (!ValidatePin(pin)) return false;
            if (initialBalance < 0) return false;

            if (_accountService.UserExists(username))
                return false;

            string pinHash = HashPin(pin);

            var user = new User(username, pinHash, initialBalance);

            _accountService.GetAllUsers().Add(user);
            return _accountService.SaveUsers();
        }

        public BaseUser? Login(string? username, string pin)
        {
            if (string.IsNullOrWhiteSpace(username)) return null;
            if (!ValidatePin(pin)) return null;

            var user = _accountService.FindUser(username);
            if (user == null) return null;

            string hash = HashPin(pin);
            if (user.PinHash != hash) return null;

            return user;
        }

        public static bool ValidatePin(string? pin)
        {
            if (string.IsNullOrWhiteSpace(pin)) return false;
            if (pin.Length != 4) return false;

            foreach (char c in pin)
            {
                if (!char.IsDigit(c))
                    return false;
            }
            return true;
        }

        public static string HashPin(string pin)
        {
            using var sha = SHA256.Create();
            byte[] bytes = Encoding.UTF8.GetBytes(pin);
            byte[] hash = sha.ComputeHash(bytes);
            return Convert.ToHexString(hash);
        }
    }
}
