using Dapper;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Npgsql;
using OSEL.BackgroundServices.Models;

namespace OSEL.BackgroundServices.Services
{
    public class PostgreDataExportBackgroundService : BackgroundService
    {
        private readonly ILogger<PostgreDataExportBackgroundService> _logger;
        private readonly PostGreFtpSetting _postGreFtpSetting;
        private readonly IBaseBackgroundService _baseBackgroundService;
        private readonly IConfiguration _configuration;
        private bool _isAudit = false;
        public PostgreDataExportBackgroundService(ILogger<PostgreDataExportBackgroundService> logger,
            IOptions<PostGreFtpSetting> postGreFtpSetting,
            IBaseBackgroundService baseBackgroundService,
            IConfiguration configuration)
        {
            _configuration = configuration;
            _logger = logger;
            _postGreFtpSetting = postGreFtpSetting.Value;
            _baseBackgroundService = baseBackgroundService;
            _isAudit = Convert.ToBoolean(_configuration["IsAudit"]);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            Console.WriteLine("Postgre csv export service started!");
            if (_isAudit)
                _baseBackgroundService.AuditLog("PostgreDataExportBackgroundService", "Postgre data export started!");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var delay = _baseBackgroundService.GetDelayTime(_postGreFtpSetting.ExecutionInterval);
                    await Task.Delay(delay, stoppingToken);

                    var data = await FetchDataFromPostGreDatabase();
                    if (_isAudit)
                        _baseBackgroundService.AuditLog("PostgreDataExportBackgroundService", JsonConvert.SerializeObject(data));

                    if (data.Count() > 0)
                    {
                        _baseBackgroundService.ExportToCsv(data, _postGreFtpSetting.StoreName, _postGreFtpSetting.FileName);
                        if (_isAudit)
                            _baseBackgroundService.AuditLog("PostgreDataExportBackgroundService", "file created!");
                    }
                }
                catch (OperationCanceledException)
                {
                    _logger.LogInformation("PostgreDataExportBackgroundService: Background service was cancelled.");
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError($"PostgreDataExportBackgroundService: Error {ex.Message}");
                }
            }
        }

        private Task<IEnumerable<DataModel>> FetchDataFromPostGreDatabase()
        {
            (DateTime fromDate , DateTime toDate) = _baseBackgroundService.GetExecutionDateRange();

            using (var connection = new NpgsqlConnection(_postGreFtpSetting.Connection))
            {
                connection.Open();
                var query = "select date_time_of_exit as date, " +
                    "parking_fee_gross as amount, " +
                    "transaction_id as receipt_no, " +
                    "ticket_id as order_no, " +
                    "mode_of_payment as payment_mode, " +
                    "exit_device_name as pos_no, " +
                    "'HOURLY TICKET' as ticket_type " +
                    "from fastag_audit_report " +
                    $"where date_time_of_exit between '{fromDate}' and '{toDate}' and " +
                    "parking_fee_gross > 0";

                return Task.FromResult(connection.Query<DataModel>(query));
            }
        }
    }
}
