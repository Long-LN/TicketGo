using Lib.Utils;

namespace Service.Admin.Helper
{
    internal static class CreateClientHelperExtentsions
    {
        public static HttpClient APIsCDN1400(this IHttpClientFactory httpClientFactory, string apiKey = "")
        {
            var client = httpClientFactory.CreateClient("APIsCDN1400");
            if (!string.IsNullOrEmpty(apiKey))
            {
                client.DefaultRequestHeaders.Add("X-API-KEY", Config.GenerateAPIKey(apiKey));
            }
            return client;
        }
    }
}
