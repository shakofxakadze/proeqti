using System;

namespace ATMConsoleApp.Models
{
    public class LoanRequest
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Username { get; set; } = "";
        public decimal Amount { get; set; }
        public string Status { get; set; } = "Pending";
        public DateTime RequestedAt { get; set; } = DateTime.Now;

        public string? DecidedBy { get; set; }
        public DateTime? DecidedAt { get; set; }
    }
}
