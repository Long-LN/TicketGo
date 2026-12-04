using Lib.Utils;

namespace CMS.Helpers
{
    public static class CreateClientHelperExtentsions
    {
        public static HttpClient APIsAdmin1400(this IHttpClientFactory httpClientFactory, string apiKey = "")
        {
            var client = httpClientFactory.CreateClient("APIsAdmin1400");
            if (!string.IsNullOrEmpty(apiKey))
            {
                client.DefaultRequestHeaders.Add("X-API-KEY", Config.GenerateAPIKey(apiKey));
            }
            return client;
        }
        public static HttpClient APIsCDN(this IHttpClientFactory httpClientFactory, string apiKey = "")
        {
            var client = httpClientFactory.CreateClient("APIsCDN");
            if (!string.IsNullOrEmpty(apiKey))
            {
                client.DefaultRequestHeaders.Add("X-API-KEY", Config.GenerateAPIKey(apiKey));
            }
            return client;
        }
    }
}
