using APIClient.LibraryAPIs.IAPIClient;
using APIClient.LibraryAPIs.Models;
using Lib.Utils;
using Lib.Utils.Attributes;
using Lib.Utils.Enum;
using Lib.Utils.Extentions;
using Lib.Utils.Models;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;
using static APIClient.LibraryAPIs.Models.ClientRequest.LibraryAPIs;
using static APIClient.LibraryAPIs.Models.ClientResponse.LibraryAPIs;
using static Lib.Utils.Enum.Enums;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace APIClient.LibraryAPIs.APIClient
{

    public class SendOTPClient : ISendOTPClient, IApiClient, IHttpClientConfigurable
    {
        private readonly HttpClient httpClient;
        private readonly IConfiguration configuration;

        public SendOTPClient(HttpClient httpClient, IConfiguration configuration)
        {
            this.httpClient = httpClient;
            this.configuration = configuration;
        }

        public void Configure(HttpClient client, IConfiguration configuration)
        {
        }
        [LogParameter]
        public async Task<ClientResponse.LibraryAPIs.SMSOTP> SendSMS(ClientRequest.LibraryAPIs.SendOTP requestData)
        {
            var urlSendSMS = $"{Config.GetAppsetting("SEND_SMS_OTP_BRAND_URL")}/GateCard/v1.0/SendSms";
            var secretKey = Config.GetAppsetting("SEND_SMS_OTP_BRAND_KEY");
            requestData.serviceId = "999";
            requestData.brandName = "Legacy";
            var responseSecure = new ClientResponse.LibraryAPIs.SMSOTP();
            var dataSign = $"{requestData.ObjectToString()}{secretKey}";
            var sign = Encrypt.MD5(dataSign);
            NLogLogger.LogInfo($"dataSign({sign}): {dataSign}");
            var reqPartner = new
            {
                RequestData = new
                {
                    requestData.mobile,
                    requestData.smsContent,
                    requestData.serviceId,
                    requestData.brandName,
                    requestData.telco
                },
                Signature = sign
            };
#if BLUEGREEN
            responseSecure = await httpClient.PostAsync<ClientResponse.LibraryAPIs.SMSOTP>(reqPartner, urlSendSMS);
#else
            responseSecure.ResponseCode = 1;
#endif

            return responseSecure;
        }

        [LogParameter]
        public async Task<SendMailResponse> SendEmail(ClientRequest.LibraryAPIs.SendEmail requestData)
        {
            var raw = new
            {
                template_name = requestData.template_name,
                toEmail = requestData.toEmail,
                fromEmail = "ticket",
                manualSubject = requestData.manualSubject,
                variables = requestData.variables
            };

            var header = new Dictionary<string, string>()
            {
                { "Authorization", "Bearer jfkdlajfkldsa89043242JK" }
            };
            var response = await httpClient.PostAsync<SendMailResponse>(raw, $"{Config.GetAppsetting("ServiceSendEmail")}sendEmail", header);
            return response;
        }
        [LogParameter]
        public async Task<ClientResponse.LibraryAPIs.ZaloOTPSendMessage_ResponseData> SendZaloOTP(ClientRequest.LibraryAPIs.SendZaloOTP requestData)
        {
            var urlSend_ZaloMessage = $"{Config.GetAppsetting("SEND_ZALO_MESSAGE_URL")}/sendMessage";
            NLogLogger.LogInfo($"SEND_ZALO_MESSAGE_URL: {urlSend_ZaloMessage}");
            var responseSecure = new ZaloOTPSendMessage_ResponseData();
            var data = new
            {
                phone = requestData.phone,
                template_id = requestData.template_id,
                template_data = requestData.template_data
            };
            responseSecure = await httpClient.PostAsync<ZaloOTPSendMessage_ResponseData>(data, urlSend_ZaloMessage);
            return responseSecure;
        }
    }
}
