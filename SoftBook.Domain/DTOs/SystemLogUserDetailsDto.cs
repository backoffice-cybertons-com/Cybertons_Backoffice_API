using System;

namespace SoftBook.Domain.DTOs
{
    public class SystemLogUserDetailsDto
    {
        public string Username { get; set; } = string.Empty;
        public string? InvNo { get; set; }
        public DateTime? InvDate { get; set; }
        public long LogId { get; set; }
        public DateTime? LogTime { get; set; }
        public string? ModuleName { get; set; }
        public string? Message { get; set; }
        public int UserId { get; set; }
        public string? ActionType { get; set; }
        public int CompanyId { get; set; }
        public int? SpUniqueCode { get; set; }
        public int TotalRecords { get; set; }
    }
}
