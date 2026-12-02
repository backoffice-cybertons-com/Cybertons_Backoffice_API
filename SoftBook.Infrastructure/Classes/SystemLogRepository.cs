using Microsoft.Extensions.Configuration;
using Npgsql;
using SoftBook.Domain.Data;
using SoftBook.Domain.DTOs;
using SoftBook.Domain.RepositoryInterfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace SoftBook.Infrastructure.Classes
{
    public class SystemLogRepository : BaseDAL, ISystemLogRepository
    {
        public SystemLogRepository(IConfiguration configuration, ITenantProvider tenantProvider)
            : base(configuration, tenantProvider)
        {
        }

        public async Task InsertAsync(
            int companyId,
            int userId,
            string actionType,
            string? moduleName = null,
            int? recordId = null,
            string? logMessage = null)
        {
            var message = logMessage;
            if (string.IsNullOrWhiteSpace(message))
            {
                message = recordId.HasValue
                    ? $"{actionType} record {recordId.Value}"
                    : actionType;
            }

            await ExecuteNonQueryAsync(@"
                INSERT INTO public.tab_system_log (
                    log_time, module_name, message, user_id, action_type, company_id
                ) VALUES (
                    CURRENT_TIMESTAMP, @p_module_name, @p_message, @p_user_id, @p_action_type, @p_company_id
                )",
                cmd =>
                {
                    cmd.Parameters.AddWithValue("p_module_name", (object?)moduleName ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("p_message", (object?)message ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("p_user_id", userId);
                    cmd.Parameters.AddWithValue("p_action_type", actionType);
                    cmd.Parameters.AddWithValue("p_company_id", companyId);
                },
                CommandType.Text);
        }

        public async Task<List<SystemLogDatewiseSummaryDto>> GetDatewiseSummaryAsync(
     int companyId,
     DateTime fromDate,
     DateTime toDate)
        {
            return await ExecuteReaderAsync(@"
        SELECT *
        FROM public.fn_system_log_datewise_summary(
            @p_company_id,
            @p_from_date,
            @p_to_date
        )",
                cmd =>
                {
                    cmd.Parameters.AddWithValue("p_company_id", companyId);

                    cmd.Parameters.Add(new NpgsqlParameter("p_from_date", NpgsqlTypes.NpgsqlDbType.Date)
                    {
                        Value = fromDate.Date
                    });

                    cmd.Parameters.Add(new NpgsqlParameter("p_to_date", NpgsqlTypes.NpgsqlDbType.Date)
                    {
                        Value = toDate.Date
                    });
                },
                reader => new SystemLogDatewiseSummaryDto
                {
                    UserId = Convert.ToInt32(reader["user_id"]),
                    Username = reader["username"]?.ToString() ?? string.Empty,
                    LoginCount = Convert.ToInt32(reader["login_count"]),
                    LogoutCount = Convert.ToInt32(reader["logout_count"]),
                    AddCount = Convert.ToInt32(reader["add_count"]),
                    EditCount = Convert.ToInt32(reader["edit_count"]),
                    DeleteCount = Convert.ToInt32(reader["delete_count"])
                },
                CommandType.Text);
        }

        public async Task<List<SystemLogUserDetailsDto>> GetUserDetailsAsync(
            int companyId,
            int userId,
            DateTime fromDate,
            DateTime toDate,
            string actionType,
            int pageNumber = 1,
            int pageSize = 5)
        {
            return await ExecuteReaderAsync(@"
        SELECT *
        FROM public.fn_system_log_user_details(
            @p_company_id,
            @p_user_id,
            @p_from_date,
            @p_to_date,
            @p_action_type,
            @p_page_number,
            @p_page_size
        )",
                cmd =>
                {
                    cmd.Parameters.AddWithValue("p_company_id", companyId);
                    cmd.Parameters.AddWithValue("p_user_id", userId);
                    cmd.Parameters.Add(new NpgsqlParameter("p_from_date", NpgsqlTypes.NpgsqlDbType.Date)
                    {
                        Value = fromDate.Date
                    });
                    cmd.Parameters.Add(new NpgsqlParameter("p_to_date", NpgsqlTypes.NpgsqlDbType.Date)
                    {
                        Value = toDate.Date
                    });
                    cmd.Parameters.AddWithValue("p_action_type", actionType);
                    cmd.Parameters.AddWithValue("p_page_number", pageNumber);
                    cmd.Parameters.AddWithValue("p_page_size", pageSize);
                },
                reader => new SystemLogUserDetailsDto
                {
                    Username = reader["username"]?.ToString() ?? string.Empty,
                    InvNo = reader["inv_no"] == DBNull.Value ? null : reader["inv_no"]?.ToString(),
                    InvDate = reader["inv_date"] == DBNull.Value ? null : Convert.ToDateTime(reader["inv_date"]),
                    LogId = Convert.ToInt64(reader["log_id"]),
                    LogTime = reader["log_time"] == DBNull.Value ? null : Convert.ToDateTime(reader["log_time"]),
                    ModuleName = reader["module_name"] == DBNull.Value ? null : reader["module_name"]?.ToString(),
                    Message = reader["message"] == DBNull.Value ? null : reader["message"]?.ToString(),
                    UserId = Convert.ToInt32(reader["user_id"]),
                    ActionType = reader["action_type"] == DBNull.Value ? null : reader["action_type"]?.ToString(),
                    CompanyId = Convert.ToInt32(reader["company_id"]),
                    SpUniqueCode = reader["sp_unique_code"] == DBNull.Value ? null : Convert.ToInt32(reader["sp_unique_code"]),
                    TotalRecords = Convert.ToInt32(reader["total_records"])
                },
                CommandType.Text);
        }
    }
}
