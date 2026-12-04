using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Threading.Tasks;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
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

            NLogLogger.LogInfo($"url: {httpClient.BaseAddress}{request.RequestUri}");
            NLogLogger.LogInfo($"header: {request.Headers}");
            NLogLogger.LogInfo($"requestData: {requestData.ObjectToString()}");
            var response = await httpClient.SendAsync(request);
            string responseStr = response.Content.ReadAsStringAsync().Result;
            return responseStr;
        }

        public static async Task<TypeResponseData> PostAsync<TypeResponseData>(this HttpClient httpClient, object requestData, string endpoint)
        {
            try
            {
                var requestString = JsonConvert.SerializeObject(requestData);
                var data = new StringContent(requestString, Encoding.UTF8, "application/json");
                var response = await httpClient.PostAsync(endpoint, data);
                string responseStr = response.Content.ReadAsStringAsync().Result;
                if (response.StatusCode != System.Net.HttpStatusCode.OK)
                {
                    BestEffortDiagnostics.Write(() => NLogLogger.LogInfo($"HTTP POST failed. ResponseType={typeof(TypeResponseData).FullName} CorrelationId={System.Diagnostics.Activity.Current?.TraceId}"));
                    BestEffortDiagnostics.Write(() => NLogLogger.LogInfo($"HTTP POST response: HttpStatus={(int)response.StatusCode}"));
                    return default;
                }

                var responseData = JsonConvert.DeserializeObject<TypeResponseData>(responseStr);
                return responseData;
            }
            catch (Exception ex)
            {
                BestEffortDiagnostics.Write(() => NLogLogger.LogInfo(
                    $"-6699 HTTP POST failed. ResponseType={typeof(TypeResponseData).FullName} CorrelationId={System.Diagnostics.Activity.Current?.TraceId} "
                    + $"ExceptionType={ex.GetType().FullName} HResult={ex.HResult} StackTrace={ex.StackTrace}"));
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

        public static async Task<TypeResponseData> GetAsync<TypeResponseData>(this HttpClient httpClient, string endpoint)
        {
            var response = await httpClient.GetAsync(endpoint);
            string responseStr = response.Content.ReadAsStringAsync().Result;
            var responseData = JsonConvert.DeserializeObject<TypeResponseData>(responseStr);
            return responseData;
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

        /// <summary>
        /// Gửi dữ liệu multipart và đọc phản hồi ứng dụng kể cả khi HTTP báo lỗi.
        /// </summary>
        /// <param name="diagnostics">Bộ ghi lỗi tùy chọn, được cô lập khỏi kết quả và ngoại lệ của thao tác.</param>
        public static async Task<TypeResponseData> PostFormDataAsync<TypeResponseData>(this HttpClient httpClient, object requestData, string endpoint, ILogger diagnostics = null)
        {
            int? httpStatus = null;
            var stage = "multipart";
            var failureLogged = false;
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
                stage = "upload";
                var response = await httpClient.PostAsync(endpoint, formData);
                httpStatus = (int)response.StatusCode;
                stage = "response";
                if (diagnostics != null && !response.IsSuccessStatusCode)
                {
                    BestEffortDiagnostics.Write(() => diagnostics.LogError("Media upload failed. Stage={Stage} FailureCategory={FailureCategory} HttpStatus={HttpStatus}",
                        stage, "UPLOAD_HTTP_FAILURE", httpStatus));
                    failureLogged = true;
                }
                var result = response.Content.ReadAsStringAsync().Result;
                if (diagnostics == null && !response.IsSuccessStatusCode)
                {
                    BestEffortDiagnostics.Write(() => NLogLogger.LogInfo($"PostFormDataAsync HTTP {(int)response.StatusCode} Stage={stage}"));
                }
                var responseData = JsonConvert.DeserializeObject<TypeResponseData>(result);
                return responseData;
            }
            catch (Exception ex)
            {
                if (diagnostics == null)
                {
                    BestEffortDiagnostics.Write(() => NLogLogger.LogInfo(
                        $"PostFormDataAsync failed. Stage={stage} HttpStatus={httpStatus} "
                        + $"ExceptionType={ex.GetType().FullName} HResult={ex.HResult} StackTrace={ex.StackTrace}"));
                }
                else if (!failureLogged)
                {
                    BestEffortDiagnostics.Write(() =>
                    {
                        var failureCategory = ex is JsonException ? "INVALID_UPLOAD_RESPONSE"
                            : stage == "multipart" ? "PRE_UPLOAD_VALIDATION_REJECTED" : "UPLOAD_TRANSPORT_FAILURE";
                        diagnostics.LogError("Media upload failed. Stage={Stage} FailureCategory={FailureCategory} HttpStatus={HttpStatus} ExceptionType={ExceptionType}",
                            stage, failureCategory, httpStatus, ex.GetType().Name);
                    });
                }
                throw;
            }
        }
    }

}
