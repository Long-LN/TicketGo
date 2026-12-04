using APIClient.Ticket.CDN.IAPIClient;
using Lib.Utils;
using Lib.Utils.Extentions;
using Lib.Utils.Models;
using Microsoft.Extensions.Configuration;
using static APIClient.Ticket.CDN.Models.ClientRequest.CircusAPIsCDN;

namespace APIClient.Ticket.CDN.APIClient
{
    public class MediaClient : IMediaClient, IApiClient, IHttpClientConfigurable
    {
        public async Task<DataResponsive> UploadCareerCvAsync(Microsoft.AspNetCore.Http.IFormFile file, CancellationToken cancellationToken)
        {
            using var content = new MultipartFormDataContent();
            await using var stream = file.OpenReadStream();
            content.Add(new StreamContent(stream), "File", "cv" + Path.GetExtension(file.FileName).ToLowerInvariant());
            using var response = await httpClient.PostAsync("v1.0/UploadCareerCv", content, cancellationToken);
            response.EnsureSuccessStatusCode();
            return await System.Net.Http.Json.HttpContentJsonExtensions.ReadFromJsonAsync<DataResponsive>(response.Content, cancellationToken)
                ?? throw new InvalidDataException("CDN returned an empty response.");
        }

        private readonly string keyConfigURL = "APIClient:TicketAPIsCDN";
        private readonly HttpClient httpClient;

        public MediaClient(HttpClient httpClient, IConfiguration configuration)
        {
            this.httpClient = httpClient;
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
            NLogLogger.Info($"requestData : {requestData.ObjectToString()}");
            var responseData = await httpClient.PostFormDataAsync<DataResponsive>(requestData, endpoint);
            NLogLogger.Info($"responseData : {responseData.ObjectToString()}");
            return responseData;
        }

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
                listTask.Add(httpClient.PostFormDataAsync<DataResponsive>(singleRequestData, "v1.0/UploadObject"));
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

    }
}
