using SoftBook.Domain.DTOs;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SoftBook.Application.Interfaces
{
    public interface IDashboardService
    {
        Task<string> GetDashboardDataAsync(DashboardRequestDto request);
        Task<List<WeeklyTermsDetailDto>> GetOutstandingWeeklyTermsDetailsAsync(int companyId, DateTime asOfDate, string partyType, string termsRange);
        Task<List<CashBankPartyDetailDto>> GetCashBankPartyDetailsAsync(int companyId, DateTime fromDate, DateTime toDate, string accountGroup);
    }
}
