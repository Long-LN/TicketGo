using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Http;
using Newtonsoft.Json;

namespace Lib.Utils.Extentions
{
    public static class HttpClientExtentions
    {
        public static async Task<string> PostAsync(this HttpClient httpClient, object requestData, string endpoint)
        {
            var requestString = JsonConvert.SerializeObject(requestData);
            var data = new StringContent(requestString, Encoding.UTF8, "application/json");
            var response = await httpClient.PostAsync(endpoint, data);
            string responseStr = response.Content.ReadAsStringAsync().Result;
            return responseStr;
        }

        public static async Task<TypeResponseData> PostAsync<TypeResponseData>(this HttpClient httpClient, object requestData, string endpoint, CancellationToken cancellationToken = default, bool logPayload = true)
        {
            try
            {
                var requestString = JsonConvert.SerializeObject(requestData);
                using var data = new StringContent(requestString, Encoding.UTF8, "application/json");
                using var response = await httpClient.PostAsync(endpoint, data, cancellationToken);
                string responseStr = await response.Content.ReadAsStringAsync(cancellationToken);
                if (response.StatusCode != System.Net.HttpStatusCode.OK)
                {
                    if (logPayload)
                    {
                        NLogLogger.LogInfo($"URL[{httpClient.BaseAddress}][{endpoint}] | RequestData: {requestString}");
                        NLogLogger.LogInfo($"responseStr(StatusCode = {response.StatusCode}): {responseStr}");
                    }
                    else
                    {
                        NLogLogger.LogWarning($"HTTP POST [{endpoint}] trả trạng thái {response.StatusCode}.");
                    }
                    return default;
                }

                var responseData = JsonConvert.DeserializeObject<TypeResponseData>(responseStr);
                return responseData;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                if (logPayload)
                {
                    NLogLogger.PublishException(ex, $"-6699 ");
                }
                else
                {
                    NLogLogger.LogWarning($"HTTP POST [{endpoint}] thất bại ({ex.GetType().Name}).");
                }
                return default;
            }
        }

        public static async Task<TypeResponseData> PostAsync<TypeResponseData>(this HttpClient httpClient, object requestData, string endpoint, IDictionary<string, string> headers)
        {
            try
            {
                var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
                foreach (var header in headers)
                {
                    request.Headers.Add(header.Key, header.Value);
                }
                var requestString = JsonConvert.SerializeObject(requestData);
                var data = new StringContent(requestString, Encoding.UTF8, "application/json");
                request.Content = data;

                var response = await httpClient.SendAsync(request);
                string responseStr = response.Content.ReadAsStringAsync().Result;
                if (response.StatusCode != System.Net.HttpStatusCode.OK)
                {
                    NLogLogger.LogInfo($"URL[{httpClient.BaseAddress}][{endpoint}] | RequestData: {requestString}");
                    NLogLogger.LogInfo($"responseStr(StatusCode = {response.StatusCode}): {responseStr}");
                    return default;
                }

                var responseData = JsonConvert.DeserializeObject<TypeResponseData>(responseStr);
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, $"-6699 ");
                return default;
            }
        }

        public static async Task<string> PostAsync(this HttpClient httpClient, object requestData, string endpoint, IDictionary<string, string> headers)
        {

            var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
            foreach (var header in headers)
            {
                request.Headers.Add(header.Key, header.Value);
            }
            var requestString = JsonConvert.SerializeObject(requestData);
            var data = new StringContent(requestString, Encoding.UTF8, "application/json");
            request.Content = data;

            var response = await httpClient.SendAsync(request);
            string responseStr = response.Content.ReadAsStringAsync().Result;
            if (response.StatusCode != System.Net.HttpStatusCode.OK)
            {
                NLogLogger.LogInfo($"URL[{httpClient.BaseAddress}][{endpoint}] | header: {request.Headers} RequestData: {requestString}");
                NLogLogger.LogInfo($"responseStr(StatusCode = {response.StatusCode}): {responseStr}");
                return default;
            }
            return responseStr;
        }

        public static async Task<TypeResponseData> GetAsync<TypeResponseData>(this HttpClient httpClient, string endpoint)
        {
            try
            {
                var response = await httpClient.GetAsync(endpoint);
                string responseStr = response.Content.ReadAsStringAsync().Result;
                if (response.StatusCode != System.Net.HttpStatusCode.OK)
                {
                    NLogLogger.LogInfo($"URL[{httpClient.BaseAddress}][{endpoint}]");
                    NLogLogger.LogInfo($"responseStr(StatusCode = {response.StatusCode}): {responseStr}");
                    return default;
                }

                var responseData = JsonConvert.DeserializeObject<TypeResponseData>(responseStr);
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, $"-6699 ");
                return default;
            }
        }

        public static async Task<TypeResponseData> GetAsync<TypeResponseData>(this HttpClient httpClient, IDictionary<string, string> headers, string endpoint)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
            foreach (var header in headers)
            {
                request.Headers.Add(header.Key, header.Value);
            }
            var response = await httpClient.SendAsync(request);
            string responseStr = response.Content.ReadAsStringAsync().Result;
            var responseData = JsonConvert.DeserializeObject<TypeResponseData>(responseStr);
            return responseData;
        }

        public static async Task<TypeResponseData> PostFormDataAsync<TypeResponseData>(this HttpClient httpClient, object requestData, string endpoint)
        {
            try
            {
                // Tạo MultipartFormDataContent
                var formData = new MultipartFormDataContent();

                // Lấy danh sách các thuộc tính của đối tượng
                PropertyInfo[] properties = requestData.GetType().GetProperties();

                foreach (var property in properties)
                {
                    // Lấy giá trị của thuộc tính
                    var value = property.GetValue(requestData);

                    // Kiểm tra nếu thuộc tính là IFormFile
                    if (value is IFormFile formFile)
                    {
                        if (formFile.Length > 0)
                        {
                            formData.Add(new StreamContent(formFile.OpenReadStream())
                            {
                                Headers =
                                {
                                    ContentLength = formFile.Length,
                                    ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(formFile.ContentType)
                                }
                            }, property.Name, formFile.FileName);
                        }
                    }
                    else
                    {
                        // Thêm các thuộc tính khác vào form data
                        if (value != null)
                        {
                            formData.Add(new StringContent(value.ToString()), property.Name);
                        }
                    }
                }
                var response = await httpClient.PostAsync(endpoint, formData);
                var result = response.Content.ReadAsStringAsync().Result;
                var responseData = JsonConvert.DeserializeObject<TypeResponseData>(result);
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                throw;
            }
        }
    }

}
