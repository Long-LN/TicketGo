using System.Net.Http;
using System.Reflection.Metadata;
using CommunityToolkit.HighPerformance;
using Lib.Redis;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Playwright;
using Minio.DataModel.Response;
using Model.CDN;
using Service.CDN.IService;
using StackExchange.Redis;

namespace APIs.CDN.Controllers
{
    [Route("v{version:apiVersion}/[action]")]
    [ApiVersion("1.0")]
    [ValidateModel]
    [ApiController]
    public class CDNController : ControllerBase
    {
        private readonly ICDNService _cdnService;

        public CDNController(ICDNService cdnService)
        {
            _cdnService = cdnService;
        }

        [HttpPost]
        [RequestSizeLimit(11 * 1024 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = 11 * 1024 * 1024)]
        public async Task<DataResponsive<PutObjectResponse>> UploadCareerCv([FromForm] UploadCareerCvRequestData requestData, CancellationToken cancellationToken)
        {
            return await _cdnService.UploadCareerCvAsync(requestData, cancellationToken);
        }

        [HttpPost]
        [RequestSizeLimit(22 * 1024 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = 22 * 1024 * 1024)]
        public async Task<DataResponsive<PutObjectResponse>> UploadObject([FromForm] UploadObjectRequestData requestData)
        {
            var responseData = new DataResponsive<PutObjectResponse>();
            responseData = await _cdnService.UploadObjectAsync(requestData);

            return responseData;
        }

        [HttpPost]
        public async Task<DataResponsive> DeleteObjectByFullPath([FromBody] DeleteObjectByFullPathRequestData requestData)
        {
            var responseData = await _cdnService.DeleteObjectByFullPath(requestData);
            return responseData;
        }

        [HttpPost]
        public async Task<DataResponsive<ObjectPagedListResponseData>> GetListObject([FromBody] GetListObjectRequestData requestData)
        {
            return await _cdnService.GetListObjectAsync(requestData);
        }
    }
}
