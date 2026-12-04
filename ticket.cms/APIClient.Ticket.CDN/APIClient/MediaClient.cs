using APIClient.Ticket.CDN.IAPIClient;
using APIClient.Ticket.CDN.Models;
using Lib.Utils;
using Lib.Utils.Extentions;
using Lib.Utils.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using System.Collections.Generic;
using static APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN;

namespace APIClient.Ticket.CDN.APIClient
{
    public class MediaClient : IMediaClient, IApiClient, IHttpClientConfigurable
    {
        private readonly string keyConfigURL = "APIClient:TicketAPIsCDN";
        private readonly HttpClient httpClient;
        private readonly ILogger<MediaClient> logger;

        public MediaClient(HttpClient httpClient, IConfiguration configuration, ILogger<MediaClient>? logger = null)
        {
            this.httpClient = httpClient;
            this.logger = logger ?? NullLogger<MediaClient>.Instance;
            var url = configuration.GetSection(keyConfigURL).Value;
            if (string.IsNullOrEmpty(url))
            {
                throw new InvalidOperationException($"{keyConfigURL}: URL is not configured.");
            }
            this.httpClient.BaseAddress = CreateBaseUri(url);
        }

        public void Configure(HttpClient client, IConfiguration configuration)
        {
            var url = configuration.GetSection(keyConfigURL).Value;
            if (string.IsNullOrEmpty(url))
            {
                throw new InvalidOperationException($"{keyConfigURL}: URL is not configured.");
            }
            client.BaseAddress = CreateBaseUri(url);
        }

        private static Uri CreateBaseUri(string url)
        {
            var normalizedUrl = url.Trim();
            if (!normalizedUrl.EndsWith("/", StringComparison.Ordinal))
            {
                normalizedUrl += "/";
            }

            return new Uri(normalizedUrl, UriKind.Absolute);
        }

        public async Task<DataResponsive> UploadImage(UploadImageRequestData requestData)
        {
            var endpoint = "v1.0/UploadObject";
            NLogLogger.Info($"requestData : Operation=UploadImage HasFile={requestData?.File != null}");
            var responseData = await httpClient.PostFormDataAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        /// <summary>
        /// Tải đồng thời các ảnh; lỗi một tác vụ không trả lại kết quả tải của các ảnh khác.
        /// </summary>
        public async Task<IEnumerable<DataResponsive>> UploadMultiImage(UploadMultiImageRequestData requestData)
        {
            var listTask = new List<Task<DataResponsive>>();
            foreach (var file in requestData.Files)
            {
                var singleRequestData = new UploadImageRequestData
                {
                    File = file,
                    FilePath = requestData.FilePath,
                };
                singleRequestData.FileName = Guid.NewGuid().ToString();
                listTask.Add(httpClient.PostFormDataAsync<DataResponsive>(singleRequestData, "v1.0/UploadObject",
                    requestData.FilePath?.StartsWith("Shows/", StringComparison.Ordinal) == true ? logger : null));
            }
            var arrResTask = await Task.WhenAll(listTask);
            return arrResTask;
        }
        public async Task<DataResponsive> UploadPdf(UploadPdfRequestData requestData)
        {
            var endpoint = "v1.0/UploadObject";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostFormDataAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }
        public async Task<DataResponsive> DeleteObject(DeleteObjectByFullPathRequestData requestData)
        {
            var endpoint = "v1.0/DeleteObjectByFullPath";
            var responseData = await httpClient.PostAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

        public async Task<IEnumerable<DataResponsive>> DeleteMultiObject(DeleteMultiObjectByFullPathRequestData requestData)
        {
            var listTask = new List<Task<DataResponsive>>();
            foreach (var file in requestData.ListPath)
            {
                var singleRequestData = new DeleteObjectByFullPathRequestData
                {
                    FullPath = file,
                };
                listTask.Add(httpClient.PostAsync<DataResponsive>(singleRequestData, "v1.0/DeleteObjectByFullPath"));
            }
            var arrResTask = await Task.WhenAll(listTask);
            return arrResTask;
        }

        public async Task<DataResponsive<ClientResponse.TicketAPIsCDN.ObjectPagedListResponseData>> GetListObject(GetListObjectRequestData requestData)
        {
            var endpoint = "v1.0/GetListObject";
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostAsync<DataResponsive<ClientResponse.TicketAPIsCDN.ObjectPagedListResponseData>>(requestData, endpoint);
            return responseData;
        }
    }
}
