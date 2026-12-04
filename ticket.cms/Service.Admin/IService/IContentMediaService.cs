using Lib.Utils;

namespace Service.Admin.IService;

public interface IContentMediaService
{
    Task<DataResponsive> Register(string fullPath, string folder, string actor);
    Task<DataResponsive> Discard(string fullPath, string folder, string actor);
    Task ProtectForSave(IEnumerable<string?> urls);
}
