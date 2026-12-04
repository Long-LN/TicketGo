using Lib.Utils;
using Minio.DataModel.Response;
using Model.CDN;

namespace Service.CDN.IService
{
    public interface ICDNService
    {
        Task<DataResponsive<PutObjectResponse>> UploadCareerCvAsync(UploadCareerCvRequestData requestData, CancellationToken cancellationToken);
        Task<DataResponsive<PutObjectResponse>> UploadObjectAsync(UploadObjectRequestData requestData);
        Task<DataResponsive> DeleteObjectByFullPath(DeleteObjectByFullPathRequestData requestData);
        Task<DataResponsive<ObjectPagedListResponseData>> GetListObjectAsync(GetListObjectRequestData requestData);
    }
}
