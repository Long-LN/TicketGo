using Lib.Utils;
using Lib.Utils.Helper;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Diagnostics;

namespace APIs.CDN.Helper
{
    public static class HttpClientFactoryHelperExtension
    {
        public static void UseHttpClientFactoryHelper(this IHost app)
        {
            var httpClientFactory = app.Services.GetRequiredService<IHttpClientFactory>();
            HttpClientFactoryHelper.Initialize(httpClientFactory);
        }
    }
}
