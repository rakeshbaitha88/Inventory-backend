using FluentFTP;
using OSEL.BackgroundServices.Models;

namespace OSEL.BackgroundServices.Helper
{
    public class FtpClientHelper
    {
    }

    public class SqlFtpClient
    {
        public FtpClient Client { get; }

        public SqlFtpClient(IConfiguration config)
        {
            var sqlFtpSetting = config.GetSection("SqlFtpSetting").Get<SqlFtpSetting>()!;

            Client = new FtpClient(sqlFtpSetting.ServerUrl)
            {
                Port = sqlFtpSetting.Port,
                Credentials = new System.Net.NetworkCredential(sqlFtpSetting.Username, sqlFtpSetting.Password),
                EncryptionMode = FtpEncryptionMode.Explicit,
            };

            Client.ValidateCertificate += (control, e) =>
            {
                e.Accept = true;
            };
            Client.Connect();
        }
    }

    public class PostgreFtpClient
    {
        public FtpClient Client { get; }

        public PostgreFtpClient(IConfiguration config)
        {
            var postGreFtpSetting = config.GetSection("PostGreFtpSetting").Get<PostGreFtpSetting>()!;

            Client = new FtpClient(postGreFtpSetting.ServerUrl)
            {
                Port = postGreFtpSetting.Port,
                Credentials = new System.Net.NetworkCredential(postGreFtpSetting.Username, postGreFtpSetting.Password),
                EncryptionMode = FtpEncryptionMode.Explicit,
            };

            Client.ValidateCertificate += (control, e) =>
            {
                e.Accept = true;
            };
            Client.Connect();
        }
    }
}
