using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Extentions;
using Microsoft.Extensions.Configuration;
using Minio;
using Minio.DataModel.Args;
using Minio.DataModel.Response;
using Model.CDN;
using Service.CDN.IService;

namespace Service.CDN.Service
{
    public class CDNService : ICDNService
    {
        private readonly IMinioClient _minioClient;
        private readonly IConfiguration _configuration;
        private readonly string _bucketName = Config.configuration.GetSection("Minio:Bucket").Value ?? "";
        private readonly string _endpoint = Config.configuration.GetSection("Minio:Endpoint").Value ?? "";
        private readonly string _urlGetMedia = Config.configuration.GetSection("Minio:URL").Value ?? "";

        /// <summary>
        /// Constructor for CDNService
        /// </summary>
        /// <param name="minioClient"></param>
        /// <param name="configuration"></param>
        public CDNService(IMinioClient minioClient, IConfiguration configuration)
        {
            _minioClient = minioClient;
            _configuration = configuration;
        }

        public async Task<DataResponsive<PutObjectResponse>> UploadCareerCvAsync(UploadCareerCvRequestData requestData, CancellationToken cancellationToken)
        {
            var responseData = new DataResponsive<PutObjectResponse>();
            if (requestData.File == null || requestData.File.Length <= 0 || requestData.File.Length > CareerCvContent.MaxBytes)
            {
                return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "CV phải có dung lượng từ 1 byte đến 10 MB.");
            }
            var extension = Path.GetExtension(requestData.File.FileName).ToLowerInvariant();
            byte[] content;
            try
            {
                using var source = requestData.File.OpenReadStream();
                using var buffer = new MemoryStream();
                var chunk = new byte[81920];
                int read;
                while ((read = await source.ReadAsync(chunk, cancellationToken)) > 0)
                {
                    if (buffer.Length + read > CareerCvContent.MaxBytes)
                    {
                        throw new InvalidDataException("CV exceeds 10 MB.");
                    }
                    buffer.Write(chunk, 0, read);
                }
                content = CareerCvContent.Validate(buffer.ToArray(), extension);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException && ex is not OperationCanceledException)
            {
                return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "CV không đúng định dạng PDF, DOC hoặc DOCX hợp lệ.");
            }
            try
            {
                using var stream = new MemoryStream(content);
                var objectName = $"Ticket/Recruitment/{Guid.NewGuid():N}{extension}";
                var contentType = extension == ".pdf" ? "application/pdf" : extension == ".doc"
                    ? "application/msword" : "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
                var result = await _minioClient.PutObjectAsync(new PutObjectArgs().WithBucket(_bucketName)
                    .WithObject(objectName).WithStreamData(stream).WithObjectSize(stream.Length).WithContentType(contentType), cancellationToken);
                NLogLogger.LogInfo($"Career CV upload: object={objectName}; status={(int)result.ResponseStatusCode}.");
                return responseData.returnData(result, result.ResponseStatusCode == System.Net.HttpStatusCode.OK ? EResponseCode.SUCCESS : EResponseCode.FAIL,
                    "", $"{_urlGetMedia.TrimEnd('/')}/{_bucketName}/{objectName}");
            }
            catch (Exception ex)
            {
                NLogLogger.LogInfo($"Career CV upload failed: type={ex.GetType().Name}.");
                return responseData.returnData(EResponseCode.EXCEPTION, "Chưa tải được CV. Vui lòng thử lại sau.");
            }
        }

        /// <summary>
        /// Kiểm tra và upload file từ 1 byte đến 20 MB vào thư mục media được phép.
        /// JPG/JPEG/PNG và WebP tĩnh dùng chung chính sách ảnh raster: mã hóa lại, tối đa 25 triệu pixel.
        /// SVG tĩnh cần AllowSvg, MIME image/svg+xml và thư mục CMS-Editor, Staff, SitePartner hoặc Capability;
        /// từ chối mã thực thi, tham chiếu không an toàn và hoạt ảnh trước khi lưu.
        /// </summary>
        public async Task<DataResponsive<PutObjectResponse>> UploadObjectAsync(UploadObjectRequestData requestData)
        {
            var req_id = requestData.GetRequestID();
            var responseData = new DataResponsive<PutObjectResponse>();
            try
            {
                if (requestData.File == null || requestData.File.Length <= 0 || requestData.File.Length > UploadContent.MaxBytes
                    || !ContentSecurity.IsAllowedFolder(requestData.FilePath))
                {
                    responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Invalid upload folder or file size (maximum 20 MB).");
                    return responseData;
                }
                var fileExtension = Path.GetExtension(requestData.File.FileName).ToLowerInvariant();
                if (fileExtension is not (".jpg" or ".jpeg" or ".png" or ".webp")
                    && !(fileExtension == ".svg" && requestData.AllowSvg && new[] { "CMS-Editor", "Staff", "SitePartner", "Capability" }.Contains(requestData.FilePath)
                        && string.Equals(requestData.File.ContentType?.Split(';')[0].Trim(), "image/svg+xml", StringComparison.OrdinalIgnoreCase)))
                {
                    responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "File type is not allowed in this folder.");
                    return responseData;
                }
                byte[] normalized;
                try
                {
                    using var source = requestData.File.OpenReadStream();
                    using var buffer = new MemoryStream();
                    var chunk = new byte[81920];
                    int read;
                    while ((read = await source.ReadAsync(chunk)) > 0)
                    {
                        if (buffer.Length + read > UploadContent.MaxBytes) throw new InvalidDataException("File too large.");
                        buffer.Write(chunk, 0, read);
                    }
                    normalized = UploadContent.ValidateAndNormalize(buffer.ToArray(), fileExtension);
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Invalid or unsafe file content.");
                    return responseData;
                }
                using (var stream = new MemoryStream(normalized))
                {
                    var fullFilePath = $"{requestData.FilePath}/{Guid.NewGuid():N}{fileExtension}";
                    var contentType = fileExtension == ".svg" ? "image/svg+xml" : fileExtension == ".pdf" ? "application/pdf"
                        : fileExtension == ".webp" ? "image/webp" : fileExtension == ".png" ? "image/png" : "image/jpeg";
                    PutObjectArgs putObjectArgs = new PutObjectArgs()
                                                  .WithBucket(_bucketName)
                                                  .WithObject($"Ticket/{fullFilePath}")
                                                  .WithStreamData(stream)
                                                  .WithObjectSize(stream.Length)
                                                  .WithContentType(contentType);
                    var result = await _minioClient.PutObjectAsync(putObjectArgs);
                    responseData.returnData(result, result.ResponseStatusCode == System.Net.HttpStatusCode.OK ? EResponseCode.SUCCESS : EResponseCode.FAIL,
                                            result.ResponseContent,
                                            $"{_urlGetMedia}/{_bucketName}/{result.ObjectName}");
                }
                NLogLogger.LogInfo($"<{req_id}> responseData: {responseData}");
                return responseData;

            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, req_id);
                responseData.returnData(EResponseCode.EXCEPTION);
                NLogLogger.LogInfo($"<{req_id}> responseData: {responseData}");
                return responseData;
            }
        }

        public async Task<DataResponsive> DeleteObjectByFullPath(DeleteObjectByFullPathRequestData requestData)
        {
            var req_id = requestData.GetRequestID();
            var responseData = new DataResponsive();
            NLogLogger.LogInfo($"<{req_id}> requestData: {requestData}");
            try
            {
                var mediaRoot = $"{_urlGetMedia.TrimEnd('/')}/{_bucketName}/Ticket/";
                if (!ContentSecurity.TryGetMediaPath(requestData.FullPath, mediaRoot, out var path)
                    || !path.Contains('/') || !ContentSecurity.IsAllowedFolder(path[..path.LastIndexOf('/')]))
                {
                    responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
                    return responseData;
                }
                await _minioClient.RemoveObjectAsync(new RemoveObjectArgs()
                    .WithBucket(_bucketName).WithObject($"Ticket/{path}"));
                responseData.returnData(EResponseCode.SUCCESS);
                NLogLogger.LogInfo($"<{req_id}> responseData: {responseData}");
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, req_id);
                responseData.returnData(EResponseCode.EXCEPTION);
                NLogLogger.LogInfo($"<{req_id}> responseData: {responseData}");
                return responseData;
            }
        }

        public async Task<DataResponsive<ObjectPagedListResponseData>> GetListObjectAsync(GetListObjectRequestData requestData)
        {
            var req_id = requestData.GetRequestID();
            var responseData = new DataResponsive<ObjectPagedListResponseData>();
            NLogLogger.LogInfo($"<{req_id}> requestData: {requestData}");
            var list = new List<ObjectItemModel>();
            try
            {
                if (requestData.Prefix != "Ticket/CMS-Editor/")
                {
                    responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
                    return responseData;
                }
                var args = new ListObjectsArgs()
                    .WithBucket(_bucketName)
                    .WithPrefix(requestData.Prefix)
                    .WithRecursive(requestData.Recursive);

                // Minio V6 API for Listing
                var asyncEnumerable = _minioClient.ListObjectsEnumAsync(args);
                
                await foreach (var item in asyncEnumerable)
                {
                    DateTime? lastModified = null;
                    if (DateTime.TryParse(item.LastModified, out var parsedLastModified))
                    {
                        lastModified = parsedLastModified;
                    }

                    if (list.Count >= requestData.MaxKeys && requestData.MaxKeys > 0)
                        break; // Dừng lại nếu đã đủ maxKeys

                    list.Add(new ObjectItemModel
                    {
                        ObjectName = item.Key,
                        IsDir = item.IsDir,
                        Size = item.Size,
                        LastModified = lastModified,
                        Url = $"{_urlGetMedia}/{_bucketName}/{item.Key}"
                    });
                }

                list = list
                    .OrderBy(x => x.IsDir)
                    .ThenByDescending(x => x.LastModified ?? DateTime.MinValue)
                    .ToList();

                var pageIndex = requestData.PageIndex <= 0 ? 1 : requestData.PageIndex;
                var pageSize = requestData.PageSize <= 0 ? 20 : requestData.PageSize;
                pageSize = Math.Min(pageSize, 100);
                var totalCount = list.Count;
                var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
                var items = list
                    .Skip((pageIndex - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                var pagedData = new ObjectPagedListResponseData
                {
                    Items = items,
                    PageIndex = pageIndex,
                    PageSize = pageSize,
                    TotalCount = totalCount,
                    TotalPages = totalPages
                };

                responseData.returnData(pagedData, EResponseCode.SUCCESS);
                NLogLogger.LogInfo($"<{req_id}> responseData: success. page {pageIndex}/{totalPages}, {items.Count}/{totalCount} items.");
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex, req_id);
                responseData.returnData(EResponseCode.EXCEPTION);
                NLogLogger.LogInfo($"<{req_id}> responseData: {responseData}");
                return responseData;
            }
        }
    }
}
