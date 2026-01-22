using System;

namespace ATMConsoleApp.Models
{

    public abstract class BaseUser
    {
        private string _pinHash = "";

        public Guid Id { get; set; } = Guid.NewGuid();
        public string Username { get; set; } = "";
        public decimal Balance { get; set; } = 0m;

        public string PinHash
        {
            get => _pinHash;
            protected set => _pinHash = value;
        }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public virtual string RoleName => "User";

        public virtual bool IsAdmin => false;

        protected BaseUser() { }

        protected BaseUser(string username, string pinHash, decimal balance)
        {
            Username = username;
            PinHash = pinHash;
            Balance = balance;
        }
    }

    public class User : BaseUser
    {
        public User() { }

        public User(string username, string pinHash, decimal balance)
            : base(username, pinHash, balance)
        {
        }
    }
}
