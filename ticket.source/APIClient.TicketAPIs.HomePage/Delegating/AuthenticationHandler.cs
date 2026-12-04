using APIClient.TicketAPIs.HomePage.IAPIClient;
using Identity.WebTicket;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace APIClient.TicketAPIs.HomePage.Delegating
{
    public class AuthenticationHandler : DelegatingHandler
    {
        private readonly IServiceProvider _serviceProvider;

        public AuthenticationHandler(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        // Dùng SemaphoreSlim để đảm bảo thread-safe khi nhiều request bị 401 cùng lúc
        private static readonly SemaphoreSlim _semaphore = new SemaphoreSlim(1, 1);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            // 1. Gắn Access Token hiện tại vào header trước khi gửi request
            var accessToken = IdentityHelper.CurrentAccount.ShortAccessToken;
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken ?? "");

            // 2. Gửi request đi
            var response = await base.SendAsync(request, cancellationToken);



            // 3. Nếu response trả về 401 Unauthorized
            if (response.StatusCode == HttpStatusCode.Unauthorized
                && !_serviceProvider.GetRequiredService<IConfiguration>().GetValue<bool>("Ticket:Local:Enabled"))
            {
                // Nếu chưa đăng nhập (không có token), không cần thiết phải gọi refresh, chỉ cần trả về response để app xử lý logout
                if (!IdentityHelper.IsAuthenticated)
                {
                    return response;
                }

                // Khoá lại để các luồng khác phải chờ, tránh việc gọi Refresh API nhiều lần cùng lúc
                await _semaphore.WaitAsync(cancellationToken);
                try
                {
                    // Kiểm tra xem token đã được luồng khác refresh trong lúc chờ chưa
                    var currentAccessToken = IdentityHelper.CurrentAccount.ShortAccessToken ?? "";

                    if (accessToken == currentAccessToken) // Token chưa đổi, tức là mình phải tự gọi refresh
                    {
                        using var scope = _serviceProvider.CreateScope();
                        var userClient = scope.ServiceProvider.GetRequiredService<IUserClient>();
                        var newToken = await userClient.RefeshToken(new Models.ClientRequest.CircusAPIs.CheckTokenValid()
                        {
                            AccessToken = IdentityHelper.CurrentAccount.RefreshToken,
                            DeviceDetail = IdentityHelper.DeviceDetail(),
                            UserId = IdentityHelper.UserID
                        });
                        if (!newToken.Status)
                        {
                            // Nếu refresh thất bại (ví dụ RefreshToken hết hạn), bắt buộc văng ra 401 để app xử lý logout
                            return response;
                        }
                        var currentUser = IdentityHelper.CurrentAccount;
                        currentUser.ShortAccessToken = newToken.Data.ShortAccessToken;
                        IdentityHelper.SetAuthen(currentUser).Wait();
                    }

                    // 4. Lấy token mới vừa được refresh thành công
                    var newAccessToken = IdentityHelper.CurrentAccount.ShortAccessToken;

                    // 5. Giải phóng response cũ bị lỗi 401
                    response.Dispose();

                    // 6. Clone request cũ và gắn token mới (Bắt buộc phải clone vì HttpRequestMessage chỉ được gửi 1 lần)
                    var clonedRequest = await CloneHttpRequestMessageAsync(request);
                    clonedRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", newAccessToken);

                    // 7. Gửi lại request với token mới
                    response = await base.SendAsync(clonedRequest, cancellationToken);
                }
                finally
                {
                    // Nhả khoá
                    _semaphore.Release();
                }
            }

            return response;
        }

        // Hàm hỗ trợ clone HttpRequestMessage
        private async Task<HttpRequestMessage> CloneHttpRequestMessageAsync(HttpRequestMessage req)
        {
            var clone = new HttpRequestMessage(req.Method, req.RequestUri)
            {
                Version = req.Version
            };

            // Clone nội dung (Body) nếu có
            if (req.Content != null)
            {
                var ms = new MemoryStream();
                await req.Content.CopyToAsync(ms).ConfigureAwait(false);
                ms.Position = 0;
                clone.Content = new StreamContent(ms);

                if (req.Content.Headers != null)
                {
                    foreach (var h in req.Content.Headers)
                    {
                        clone.Content.Headers.Add(h.Key, h.Value);
                    }
                }
            }

            // Clone các Headers
            foreach (var header in req.Headers)
            {
                clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }

            // Clone Options (.NET 6+)
            foreach (var option in req.Options)
            {
                clone.Options.Set(new HttpRequestOptionsKey<object>(option.Key), option.Value);
            }

            return clone;
        }
    }
}
