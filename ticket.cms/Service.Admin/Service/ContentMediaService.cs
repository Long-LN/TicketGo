using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using APIClient.Ticket.CDN.IAPIClient;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Helper;
using Microsoft.Extensions.Options;
using Service.Admin.IService;
using MediaRequest = APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN;

namespace Service.Admin.Service;

public sealed class ContentMediaService(IContentMediaStore store, Func<IMediaClient> mediaFactory,
    IOptionsMonitor<ImageUrlOptions> options) : IContentMediaService
{
    private sealed record Upload(string Owner, string State);

    private bool TryGetKey(string? url, string? folder, out string key)
    {
        key = string.Empty;
        var root = options.CurrentValue.ImageRootUrl;
        if (!ContentSecurity.TryGetMediaPath(url, root, out var path))
        {
            return false;
        }
        var separator = path.IndexOf('/');
        var actualFolder = separator < 0 ? string.Empty : path[..separator];
        bool managed = actualFolder is "Banner" or "SiteService" or "BusinessSector";
        bool matchesFolder = folder == null || string.Equals(folder, actualFolder);
        if (!managed || !matchesFolder || !ContentSecurity.IsImageUrl(url, root))
        {
            return false;
        }
        // All instances serving this media root must use the same Redis database.
        var identity = root.TrimEnd('/') + "/" + path;
        key = "Ticket:ContentMedia:v1:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));
        return true;
    }

    public async Task<DataResponsive> Register(string fullPath, string folder, string actor)
    {
        if (string.IsNullOrEmpty(actor) || !TryGetKey(fullPath, folder, out var key))
        {
            return new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
        }
        var value = JsonSerializer.Serialize(new Upload(actor, "Pending"));
        bool registered = await store.CompareExchange(key, null, value);
        if (!registered)
        {
            var current = await store.Read(key);
            if (!string.Equals(current, value))
            {
                return new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID,
                    "Ảnh không còn ở trạng thái chờ sử dụng.");
            }
        }
        return new DataResponsive().returnData(EResponseCode.SUCCESS);
    }

    public async Task ProtectForSave(IEnumerable<string?> urls)
    {
        foreach (var url in urls.Distinct())
        {
            if (!TryGetKey(url, null, out var key))
            {
                continue;
            }
            bool protectedForSave = false;
            for (int attempt = 0; attempt < 5; attempt++)
            {
                var current = await store.Read(key);
                var upload = current == null ? new Upload(string.Empty, "Pending") : JsonSerializer.Deserialize<Upload>(current);
                if (upload == null || upload.State is "Deleting" or "Deleted")
                {
                    throw new InvalidOperationException("Ảnh đã bị hủy hoặc đang được xóa. Vui lòng tải lại ảnh.");
                }
                if (upload.State == "Protected")
                {
                    protectedForSave = true;
                    break;
                }
                if (upload.State != "Pending")
                {
                    throw new InvalidOperationException("Không xác định được trạng thái ảnh.");
                }
                var next = JsonSerializer.Serialize(upload with { State = "Protected" });
                if (await store.CompareExchange(key, current, next))
                {
                    protectedForSave = true;
                    break;
                }
            }
            if (!protectedForSave)
            {
                throw new InvalidOperationException("Trạng thái ảnh đã thay đổi. Vui lòng thử lại.");
            }
        }
        // Protection is permanent once a DB write may start. A timeout or DB error
        // must never make a potentially committed image deletable from the browser.
    }

    public async Task<DataResponsive> Discard(string fullPath, string folder, string actor)
    {
        if (string.IsNullOrEmpty(actor) || !TryGetKey(fullPath, folder, out var key))
        {
            return new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
        }
        var current = await store.Read(key);
        var upload = current == null ? null : JsonSerializer.Deserialize<Upload>(current);
        if (upload == null || !string.Equals(upload.Owner, actor))
        {
            return new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID,
                "Không xác nhận được ảnh tải lên của bạn. Ảnh được giữ lại.");
        }
        if (upload.State == "Deleted")
        {
            return new DataResponsive().returnData(EResponseCode.SUCCESS);
        }
        if (upload.State is not ("Pending" or "Deleting"))
        {
            return new DataResponsive().returnData(EResponseCode.INPUT_EMPTY_OR_INVALID,
                "Ảnh đã được gửi lưu hoặc chưa xác định được kết quả xử lý. Ảnh được giữ lại.");
        }
        var deleting = JsonSerializer.Serialize(upload with { State = "Deleting" });
        // Deleting never becomes Pending again: retries cannot race a business save.
        if (upload.State == "Pending" && !await store.CompareExchange(key, current, deleting))
        {
            return new DataResponsive().returnData(EResponseCode.DATA_CHANGED);
        }
        try
        {
            IMediaClient media;
            try
            {
                media = mediaFactory();
            }
            catch (Exception ex) when (ex is InvalidOperationException or UriFormatException)
            {
                NLogLogger.PublishException(ex);
                return new DataResponsive().returnData(EResponseCode.EXCEPTION,
                    "Không thể khởi tạo kết nối CDN. Vui lòng kiểm tra cấu hình dịch vụ.");
            }
            var result = await media.DeleteObject(new MediaRequest.DeleteObjectByFullPathRequestData { FullPath = fullPath });
            if (result?.ResponseCode != EResponseCode.SUCCESS.Id)
            {
                NLogLogger.LogInfo("Content media discard failed; state retained for safety.");
                return new DataResponsive().returnData(EResponseCode.EXCEPTION, "Chưa xác nhận được việc xóa ảnh tạm.");
            }
            await store.CompareExchange(key, deleting, JsonSerializer.Serialize(upload with { State = "Deleted" }));
            return new DataResponsive().returnData(EResponseCode.SUCCESS);
        }
        catch (Exception ex)
        {
            NLogLogger.PublishException(ex);
            return new DataResponsive().returnData(EResponseCode.EXCEPTION, "Chưa xác nhận được việc xóa ảnh tạm.");
        }
    }
}
