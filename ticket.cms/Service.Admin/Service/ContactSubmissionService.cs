using System;
using System.Threading.Tasks;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Model.Admin;
using Service.Admin.IService;

namespace Service.Admin.Service
{
    public class ContactSubmissionService : IContactSubmissionService
    {
        private readonly IContactSubmissionDAO _contactSubmissionDAO;

        public ContactSubmissionService(IContactSubmissionDAO contactSubmissionDAO)
        {
            _contactSubmissionDAO = contactSubmissionDAO;
        }

        public Task<DataResponsive<ContactSubmissionGetList_ResponseData>> GetList(ContactSubmissionGetList_RequestData requestData)
        {
            var responseData = new DataResponsive<ContactSubmissionGetList_ResponseData>();
            var returnData = new ContactSubmissionGetList_ResponseData();
            NLogLogger.LogInfo("ContactSubmissionService.GetList request");

            try
            {
                var reqDto = new ContactSubmissionGetListRequest
                {
                    Keyword = string.IsNullOrWhiteSpace(requestData.Keyword) ? null : requestData.Keyword,
                    FormType = string.IsNullOrWhiteSpace(requestData.FormType) || requestData.FormType == "0" ? "ALL" : requestData.FormType,
                    Status = string.IsNullOrWhiteSpace(requestData.Status) || requestData.Status == "0" ? "ALL" : requestData.Status,
                    FromDate = requestData.FromDate,
                    ToDate = requestData.ToDate.HasValue ? requestData.ToDate.Value.Date.AddHours(23).AddMinutes(59).AddSeconds(59) : null,
                    PageIndex = requestData.PageIndex,
                    PageSize = requestData.PageSize
                };

                var daoRes = _contactSubmissionDAO.GetList(reqDto);

                if (daoRes.ResponseCode == 1 && daoRes.Submissions != null)
                {
                    foreach (var item in daoRes.Submissions)
                    {
                        returnData.Submissions.Add(new ContactSubmissionViewModel
                        {
                            SubmissionId = item.SubmissionId,
                            CreatedDate = item.CreatedDate,
                            FullName = item.FullName,
                            PhoneNumber = item.PhoneNumber,
                            Email = item.Email,
                            FormType = item.FormType,
                            FormTypeDisplay = item.FormTypeDisplay,
                            ContentDetail = item.ContentDetail,
                            Status = item.Status,
                            StatusDisplay = item.StatusDisplay,
                            AdminNote = item.AdminNote,
                            ContactedAt = item.ContactedAt,
                            ContactedBy = item.ContactedBy,
                            InterestedProject = item.InterestedProject,
                            InterestedCourse = item.InterestedCourse,
                            AppliedPosition = item.AppliedPosition,
                            CvFileUrl = item.CvFileUrl,
                            Message = item.Message,
                            IpAddress = item.IpAddress
                        });
                    }
                    returnData.TotalRecords = daoRes.TotalRecords;
                    returnData.TotalPages = daoRes.TotalPages;
                    returnData.TotalPending = daoRes.TotalPending;
                    returnData.TotalContacted = daoRes.TotalContacted;

                    responseData.returnData(returnData, EResponseCode.SUCCESS);
                }
                else
                {
                    responseData.returnData(returnData, EResponseCode.DATA_NOT_FOUND);
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            return Task.FromResult(responseData);
        }

        public Task<DataResponsive<ContactSubmissionGetById_ResponseData>> GetById(long submissionId)
        {
            var responseData = new DataResponsive<ContactSubmissionGetById_ResponseData>();
            var returnData = new ContactSubmissionGetById_ResponseData();
            NLogLogger.LogInfo($"ContactSubmissionService.GetById request: {submissionId}");

            try
            {
                var daoRes = _contactSubmissionDAO.GetById(submissionId);
                if (daoRes.ResponseCode == 1 && daoRes.Data != null && daoRes.Data.SubmissionId > 0)
                {
                    returnData.Data = new ContactSubmissionViewModel
                    {
                        SubmissionId = daoRes.Data.SubmissionId,
                        CreatedDate = daoRes.Data.CreatedDate,
                        FullName = daoRes.Data.FullName,
                        PhoneNumber = daoRes.Data.PhoneNumber,
                        Email = daoRes.Data.Email,
                        FormType = daoRes.Data.FormType,
                        FormTypeDisplay = daoRes.Data.FormTypeDisplay,
                        ContentDetail = daoRes.Data.ContentDetail,
                        Status = daoRes.Data.Status,
                        StatusDisplay = daoRes.Data.StatusDisplay,
                        AdminNote = daoRes.Data.AdminNote,
                        ContactedAt = daoRes.Data.ContactedAt,
                        ContactedBy = daoRes.Data.ContactedBy,
                        InterestedProject = daoRes.Data.InterestedProject,
                        InterestedCourse = daoRes.Data.InterestedCourse,
                        AppliedPosition = daoRes.Data.AppliedPosition,
                        CvFileUrl = daoRes.Data.CvFileUrl,
                        Message = daoRes.Data.Message,
                        IpAddress = daoRes.Data.IpAddress
                    };
                    responseData.returnData(returnData, EResponseCode.SUCCESS);
                }
                else
                {
                    responseData.returnData(returnData, daoRes.ResponseCode, daoRes.ResponseMessage);
                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            return Task.FromResult(responseData);
        }

        public Task<DataResponsive> UpdateStatus(long submissionId, ContactSubmissionUpdateStatus_RequestData requestData, string updatedBy)
        {
            var responseData = new DataResponsive();
            NLogLogger.LogInfo($"ContactSubmissionService.UpdateStatus request: {submissionId}");

            try
            {
                var daoRes = _contactSubmissionDAO.UpdateStatus(new ContactSubmissionUpdateStatusRequest
                {
                    SubmissionId = submissionId,
                    Status = requestData.Status,
                    AdminNote = requestData.AdminNote,
                    UpdatedBy = updatedBy
                });

                responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            return Task.FromResult(responseData);
        }

        public Task<DataResponsive> Delete(long submissionId, string deletedBy)
        {
            var responseData = new DataResponsive();
            NLogLogger.LogInfo($"ContactSubmissionService.Delete request: {submissionId}");

            try
            {
                var daoRes = _contactSubmissionDAO.Delete(new ContactSubmissionDeleteRequest
                {
                    SubmissionId = submissionId,
                    DeletedBy = deletedBy
                });

                responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
            }

            return Task.FromResult(responseData);
        }
    }
}
