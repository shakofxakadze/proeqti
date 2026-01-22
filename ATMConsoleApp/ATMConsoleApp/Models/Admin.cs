namespace ATMConsoleApp.Models
{
    public class Admin : BaseUser
    {
        public Admin() { }

        public Admin(string username, string pinHash, decimal balance)
            : base(username, pinHash, balance)
        {
        }

        public override string RoleName { get { return "Admin"; } }
        public override bool IsAdmin { get { return true; } }
    }
}