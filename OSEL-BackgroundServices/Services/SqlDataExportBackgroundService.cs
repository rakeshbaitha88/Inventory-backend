using Dapper;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using OSEL.BackgroundServices.Models;
using System.Data.SqlClient;

namespace OSEL.BackgroundServices.Services
{
    public class SqlDataExportBackgroundService : BackgroundService
    {
        private readonly ILogger<SqlDataExportBackgroundService> _logger;
        private readonly SqlFtpSetting _sqlFtpSetting;
        private readonly IBaseBackgroundService _baseBackgroundService;
        private readonly IConfiguration _configuration;
        private bool _isAudit = false;
        public SqlDataExportBackgroundService(ILogger<SqlDataExportBackgroundService> logger,
            IOptions<SqlFtpSetting> sqlFtpSetting,
            IBaseBackgroundService baseBackgroundService,
            IConfiguration configuration)
        {
            _configuration = configuration;
            _logger = logger;
            _sqlFtpSetting = sqlFtpSetting.Value;
            _baseBackgroundService = baseBackgroundService;
            _isAudit = Convert.ToBoolean(_configuration["IsAudit"]);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            Console.WriteLine("Sql csv export service started!");
            if (_isAudit)
                _baseBackgroundService.AuditLog("SqlDataExportBackgroundService", "Sql data export started!");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var delay = _baseBackgroundService.GetDelayTime(_sqlFtpSetting.ExecutionInterval);
                    await Task.Delay(delay, stoppingToken);

                    var data = await FetchDataFromSqlDatabase();

                    if (_isAudit)
                        _baseBackgroundService.AuditLog("SqlDataExportBackgroundService", JsonConvert.SerializeObject(data));

                    if (data.Count() > 0)
                    {
                        _baseBackgroundService.ExportToCsv(data, _sqlFtpSetting.StoreName, _sqlFtpSetting.FileName);
                        if (_isAudit)
                            _baseBackgroundService.AuditLog("SqlDataExportBackgroundService", "file created!");
                    }
                }
                catch (OperationCanceledException)
                {
                    _logger.LogInformation("SqlDataExportBackgroundService: Background service was cancelled.");
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError($"SqlDataExportBackgroundService: Error {ex.Message}");
                }
            }
        }

        private async Task<IEnumerable<DataModel>> FetchDataFromSqlDatabase()
        {
            (DateTime fromDate, DateTime toDate) = _baseBackgroundService.GetExecutionDateRange();

            using (var connection = new SqlConnection(_sqlFtpSetting.Connection))
            {
                string sqlQuery = "select amount_rateable/100 as amount, " +
                    "qtg_qtg_num as receipt_no, " +
                    "qtg_tcc_num as pos_no, " +
                    "qtg_bez_dat as date, " +
                    "qtg_tic_serial_id as order_no,  " +
                    "case when qtg_tic_art = 5 then 'SEASON PARKER' else 'HOURLY TICKET' end as ticket_type, " +
                    "case when qtg_bez_art_name = 'CASH' then 'CASH' when qtg_bez_art_name = 'CHEQUE' then 'UPI' " +
                    "when qtg_bez_art_name = 'external card payment' then 'CARD' " +
                    "when qtg_bez_art_name = 'Time cheque' and qtg_kk_num = '711111XXXXXX1112' then 'UPI' " +
                    "else 'CARD' end as payment_mode  FROM viewQuittungen  " +
                    $"where [qtg_bez_dat] between '{fromDate}' and '{toDate}' and " +
                    "qtg_tic_art not in (9, 13) and " +
                    "qtg_bez_art_name not in ('TOKEN') " +
                    "order by 4 desc";

                var data = await connection.QueryAsync<DataModel>(sqlQuery);

                return data;
            }
        }

    }

}
