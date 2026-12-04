using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;

namespace Lib.Utils.Helper
{
    public static class HttpClientFactoryHelper
    {
        public static IHttpClientFactory? Factory { get; private set; }

        public static void Initialize(IHttpClientFactory httpClientFactory)
        {
            Factory = httpClientFactory;
        }

        public static HttpClient CreateClient(string name = "")
        {
            if (Factory == null)
            {
                throw new InvalidOperationException("HttpClientFactoryHelper is not initialized.");
            }

            return string.IsNullOrEmpty(name) ? Factory.CreateClient() : Factory.CreateClient(name);
        }
    }
}
