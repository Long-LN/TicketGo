using APIClient.Ticket.CDN.IAPIClient;
using APIClient.Ticket.CDN.Models;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Model.HomePage;
using Service.HomePage.IService;

namespace Service.HomePage.Service;

public sealed class RecruitmentService(IHomePageDAO homePageDAO, IMediaClient mediaClient) : IRecruitmentService
{
    public async Task<DataResponsive<CareerApplicationResponseData>> SubmitApplicationAsync(CareerApplicationRequestData request, string? ipAddress, CancellationToken cancellationToken)
    {
        var response = new DataResponsive<CareerApplicationResponseData>();
        string? uploadedUrl = null;
        var submissionAttempted = false;
        var stage = "validation";
        try
        {
            var validationResults = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
            if (!System.ComponentModel.DataAnnotations.Validator.TryValidateObject(request,
                new System.ComponentModel.DataAnnotations.ValidationContext(request), validationResults, true))
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Thông tin ứng tuyển không hợp lệ.");
            }
            if (request.CvFile.Length == 0)
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "CV không được để trống.");
            }
            stage = "position_lookup";
            var article = homePageDAO.GetNewsById(new HomePageGetNewsByIdRequest { ArticleID = request.ArticleID });
            if (article?.ArticleID != request.ArticleID || string.IsNullOrWhiteSpace(article.Title)
                || !string.Equals(article.CategoryName?.Trim(), "Tuyển dụng", StringComparison.OrdinalIgnoreCase))
            {
                return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Vị trí ứng tuyển không còn khả dụng.");
            }
            stage = "cv_upload";
            var upload = await mediaClient.UploadCareerCvAsync(request.CvFile, cancellationToken);
            if (upload.Status != true || upload.ResponseCode != EResponseCode.SUCCESS.Id || string.IsNullOrWhiteSpace(upload.Extend))
            {
                return response.returnData(upload.ResponseCode == EResponseCode.SUCCESS.Id ? EResponseCode.FAIL.Id : upload.ResponseCode, upload.Description);
            }
            uploadedUrl = upload.Extend;
            stage = "submission_save";
            submissionAttempted = true;
            var saved = await homePageDAO.SubmitCareerApplicationAsync(new CareerApplicationCreateRequest
            {
                FullName = request.FullName.Trim(),
                PhoneNumber = request.PhoneNumber.Trim(),
                Email = request.Email.Trim(),
                AppliedPosition = article.Title,
                CvFileUrl = uploadedUrl,
                IpAddress = ipAddress
            }, cancellationToken);
            if (saved.ResponseCode != EResponseCode.SUCCESS.Id || saved.SubmissionId <= 0)
            {
                submissionAttempted = false;
                return response.returnData(saved.ResponseCode == EResponseCode.SUCCESS.Id ? EResponseCode.FAIL.Id : saved.ResponseCode,
                    saved.ResponseMessage);
            }
            NLogLogger.LogInfo($"Career application saved: SubmissionId={saved.SubmissionId}, ArticleID={request.ArticleID}.");
            return response.returnData(new CareerApplicationResponseData
            {
                SubmissionId = saved.SubmissionId,
                AppliedPosition = article.Title
            }, saved.ResponseCode, saved.ResponseMessage);
        }
        catch (Exception ex)
        {
            // An interrupted DB response may follow a commit; preserve the CV for reconciliation.
            var httpStatus = (ex as HttpRequestException)?.StatusCode;
            NLogLogger.LogInfo($"Career application failed: ArticleID={request.ArticleID}, Stage={stage}, Type={ex.GetType().Name}, HttpStatus={(int?)httpStatus}, SubmissionAttempted={submissionAttempted}.");
            if (!submissionAttempted && stage == "cv_upload")
            {
                return response.returnData(EResponseCode.EXCEPTION, "Chưa tải được CV nên hồ sơ chưa được gửi. Vui lòng thử lại sau.");
            }
            if (!submissionAttempted)
            {
                return response.returnData(EResponseCode.EXCEPTION, "Chưa gửi được hồ sơ. Vui lòng thử lại sau.");
            }
            return response.returnData(EResponseCode.EXCEPTION, "Chưa xác nhận được hồ sơ. Vui lòng liên hệ Ticket trước khi gửi lại.");
        }
        finally
        {
            if (uploadedUrl != null && !submissionAttempted)
            {
                try
                {
                    var deleted = await mediaClient.DeleteObject(new ClientRequest.CircusAPIsCDN.DeleteObjectByFullPathRequestData { FullPath = uploadedUrl });
                    NLogLogger.LogInfo($"Career CV cleanup: Success={deleted?.Status == true}.");
                }
                catch (Exception ex)
                {
                    NLogLogger.LogInfo($"Career CV cleanup failed: Type={ex.GetType().Name}.");
                }
            }
        }
    }
}
