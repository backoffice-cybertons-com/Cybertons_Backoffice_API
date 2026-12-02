using System;

namespace SoftBook.Domain.DTOs
{
    public class WeeklyTermsDetailDto
    {
        public long PartyId { get; set; }
        public string? DisplayName { get; set; }
        public string? Contact { get; set; }
        public decimal Outstanding { get; set; }
        public string? Weekly { get; set; }
        public string? Terms { get; set; }
    }

    public class WeeklyTermsDetailsRequestDto
    {
        public int CompanyId { get; set; }
        public DateTime AsOfDate { get; set; }
        public string? PartyType { get; set; }
        public string? TermsRange { get; set; }
    }
}
