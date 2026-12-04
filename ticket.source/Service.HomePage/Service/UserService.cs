using APIClient.LibraryAPIs.IAPIClient;
using APIClient.LibraryAPIs.Models;
using DataAccess.Ticket.DAO;
using DataAccess.Ticket.DTO;
using Lib.Redis;
using Lib.Utils;
using Lib.Utils.Attributes;
using Lib.Utils.Enum;
using Lib.Utils.Extentions;
using Microsoft.IdentityModel.Tokens;
using Model.HomePage;
using Service.HomePage.IService;
using Services.Common.IService;
using Services.Common.Models;
using Services.Common.Service;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using static Lib.Utils.Enum.Enums;

namespace Service.HomePage.Service
{
    public class UserService : IUserService
    {
        private readonly IUserDAO userDAO;
        private readonly ISecurityClient securityClient;
        private readonly IAccessTokenService accessTokenService;
        private readonly IServiceRedis cache;
        private readonly ISendOTPClient sendOTPClient;
        private readonly IHomePageDAO homePageDAO;

        public UserService(IUserDAO accountDAO, ISecurityClient securityClient, IAccessTokenService accessTokenService, IServiceRedis cache, ISendOTPClient sendOTPClient, IHomePageDAO homePageDAO)
        {
            this.userDAO = accountDAO;
            this.securityClient = securityClient;
            this.accessTokenService = accessTokenService;
            this.cache = cache;
            this.sendOTPClient = sendOTPClient;
            this.homePageDAO = homePageDAO;
        }

        public async Task<DataResponsive<UserAuthenticate_ResponseData>> Authenticate(UserAuthenticate_RequestData requestData)
        {
            var responseData = new DataResponsive<UserAuthenticate_ResponseData>();
            try
            {
                var userInfo = userDAO.GetAccountInfo(new UserGetAccountInfoRequest { Username = requestData.Username });
                if (userInfo.ResponseCode <= 0)
                {
                    responseData.returnData(EResponseCode.FAIL, "Tài khoản không tồn tại");
                    NLogLogger.LogInfo($"userInfo: {userInfo.ObjectToString()}");
                    return responseData;
                }
                var passEncrypt = await securityClient.EncryptPassword(new ClientRequest.LibraryAPIs.EncryptPassword()
                {
                    Password = requestData.PasswordHash,
                    ServiceName = Config.GetAppsetting("ServiceNameEncryptPassword", "Ticket"),
                    UserName = userInfo.UserCode
                });
                var daoReq = new UserAuthenticateRequest { Username = requestData.Username, PasswordHash = passEncrypt, ClientIP = requestData.ClientIP, DeviceDetail = requestData.DeviceDetail };
                var daoRes = userDAO.Authenticate(daoReq);

                if (daoRes.ResponseCode <= 0)
                {
                    responseData.returnData(daoRes.ResponseCode, daoRes.ResponseMessage);
                    return responseData;
                }

                _ = accessTokenService.InsertUpdateAccessToken(new CheckAccessToken_RequestData()
                {
                    AccessToken = daoRes.AccessToken,
                    DeviceDetail = requestData.DeviceDetail,
                    UserID = daoRes.UserId
                });

                var returnData = new UserAuthenticate_ResponseData
                {
                    UserId = daoRes.UserId,
                    Fullname = daoRes.Fullname,
                    Email = daoRes.Email,
                    Phone = daoRes.Phone,
                    RefreshToken = daoRes.AccessToken
                };
                var token = await accessTokenService.GenerateJwtToken(new CheckAccessToken_RequestData()
                {
                    AccessToken = daoRes.AccessToken,
                    DeviceDetail = requestData.DeviceDetail,
                    UserID = daoRes.UserId,
                });
                returnData.ShortAccessToken = token;
                responseData.returnData(returnData, EResponseCode.SUCCESS, daoRes.ResponseMessage);
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                return responseData;
            }
        }
        [LogParameter]
        public async Task<DataResponsive> ChangePassword(UserChangePassword_RequestData requestData)
        {
            var responseData = new DataResponsive();
            try
            {
                var userInfo = userDAO.GetAccountInfo(new UserGetAccountInfoRequest { UserId = (int)requestData.UserId });
                if (userInfo == null)
                {
                    responseData.returnData(EResponseCode.FAIL, "Tài khoản không tồn tại");
                    NLogLogger.LogInfo($"responseData: {responseData.ObjectToString()}");
                    return responseData;
                }
                var curPassEncrypt = await securityClient.EncryptPassword(new ClientRequest.LibraryAPIs.EncryptPassword()
                {
                    Password = requestData.CurrentPassword,
                    ServiceName = Config.GetAppsetting("ServiceNameEncryptPassword", "Ticket"),
                    UserName = userInfo.UserCode
                });

                var passMD5 = Encrypt.MD5(requestData.NewPassword);
                var newPassEncrypt = await securityClient.EncryptPassword(new ClientRequest.LibraryAPIs.EncryptPassword()
                {
                    Password = passMD5,
                    ServiceName = Config.GetAppsetting("ServiceNameEncryptPassword", "Ticket"),
                    UserName = userInfo.UserCode
                });

                var daoReq = new UserChangePasswordRequest { UserId = (int)requestData.UserId, CurrentPassword = curPassEncrypt, NewPassword = newPassEncrypt };
                var daoRes = userDAO.ChangePassword(daoReq);

                if (daoRes.ResponseCode > 0)
                {
                    responseData.returnData(EResponseCode.SUCCESS, daoRes.ResponseMessage);
                }
                else
                {
                    responseData.returnData(EResponseCode.FAIL, daoRes.ResponseMessage);
                }
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                return responseData;
            }
        }

        public async Task<DataResponsive> CheckExists(UserCheckExists_RequestData requestData)
        {
            var responseData = new DataResponsive();
            try
            {
                var daoReq = new UserCheckExistsRequest { Email = requestData.Email, Phone = requestData.Phone };
                var daoRes = userDAO.CheckExists(daoReq);

                if (daoRes.ResponseCode > 0)
                {
                    responseData.returnData(EResponseCode.SUCCESS, daoRes.ResponseMessage);
                }
                else
                {
                    responseData.returnData(EResponseCode.FAIL, daoRes.ResponseMessage);
                }
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                return responseData;
            }
        }

        public async Task<DataResponsive<UserForgotPassword_ResponseData>> ForgotPassword(UserForgotPassword_RequestData requestData)
        {
            var responseData = new DataResponsive<UserForgotPassword_ResponseData>();
            try
            {
                var userInfo = userDAO.GetAccountInfo(new UserGetAccountInfoRequest { Username = requestData.AccountName });
                if (userInfo.ResponseCode <= 0)
                {
                    responseData.returnData(EResponseCode.FAIL, "Tài khoản không tồn tại");
                    NLogLogger.LogInfo($"userInfo: {userInfo.ObjectToString()}");
                    NLogLogger.LogInfo($"responseData: {responseData.ObjectToString()}");
                    return responseData;
                }
                if (userInfo.UserStatus != 1)
                {
                    responseData.returnData(EResponseCode.FAIL, "Tài khoản chưa được kích hoạt hoặc đã bị khóa");
                    NLogLogger.LogInfo($"userInfo: {userInfo.ObjectToString()}");
                    NLogLogger.LogInfo($"responseData: {responseData.ObjectToString()}");
                    return responseData;
                }
                TimeSpan? redisExpiry = null;
                var redisKey = $"{requestData.AccountName}_SendOTPForgotPassword";
                var objOTPReg = new RedisObj_SendOTP();
                if (requestData.ResetMethod == UserForgotPasswordMethod.SMS)
                {
                    if (string.IsNullOrEmpty(requestData.SecudeCode))
                    {
                        var cachedGet_Resp = await cache.StringGetAsync(redisKey);
                        if (!string.IsNullOrEmpty(cachedGet_Resp))
                        {
                            NLogLogger.LogInfo($"cachedGet_Resp({redisKey}): {cachedGet_Resp}");
                            objOTPReg = cachedGet_Resp.StringToObject<RedisObj_SendOTP>();
                            if (objOTPReg.TimeFirstSendOTP.HasValue && !objOTPReg.TimeFirstSendOTP.Value.IsExpired(TimeSpan.FromDays(1)))
                            {
                                if (!objOTPReg.TimeFirstSendOTP.IsExpired(TimeSpan.FromMinutes(1)))
                                {
                                    responseData.returnData(EResponseCode.VERIFICATION_CODE_SENT, "Mã xác thực đã được gửi. Nhập mã xác thực");
                                    NLogLogger.LogInfo($"responseData: {responseData.ObjectToString()}");
                                    return responseData;
                                }
                                if (objOTPReg.CountSent >= Convert.ToInt32(Config.GetAppsetting("MaxSendOTPPer24h", "3")))
                                {
                                    responseData.returnData(EResponseCode.OTP_EXCEEDS_DAILY_LIMIT);
                                    NLogLogger.LogInfo($"responseData: {responseData.ObjectToString()}");
                                    return responseData;
                                }
                            }
                        }

                        var createOTPrequest = new UserSecureCodeCreateRequest
                        {
                            AccountName = requestData.AccountName,
                            FeeSMS = 0,
                            NotifyType = 1,
                            ServiceID = 103,
                            Type = 1
                        };
                        var createOTPResponse = userDAO.SecureCodeCreate(createOTPrequest);
                        if (createOTPResponse.ResponseCode <= 0)
                        {
                            return responseData.returnData(EResponseCode.EXCEPTION, $"Có lỗi trong quá trình tạo mã bảo mật. Vui lòng quay lại sau");
                        }

                        var phone = userInfo.Phone.StartsWith("0") ? "84" + userInfo.Phone.Substring(1) : userInfo.Phone;
                        var templateID = Config.GetAppsetting("SEND_ZALO_OTP_TEMPLATE_ID");
                        _ = await sendOTPClient.SendZaloOTP(new ClientRequest.LibraryAPIs.SendZaloOTP()
                        {
                            phone = phone,
                            template_id = templateID,
                            template_data = new
                            {
                                otp = createOTPResponse.SecureCode
                            }
                        });

                        objOTPReg.CountSent = +1;
                        if (objOTPReg.TimeFirstSendOTP.HasValue)
                        {
                            redisExpiry = objOTPReg.TimeFirstSendOTP.Value.AddDays(1) - DateTime.Now;
                        }
                        else
                        {
                            redisExpiry = TimeSpan.FromDays(1);
                            objOTPReg.TimeFirstSendOTP = DateTime.Now;
                        }
                        var redisValue = objOTPReg.ObjectToString();
                        _ = cache.StringSetAsync(redisKey, redisValue, redisExpiry);
                        return responseData.returnData(EResponseCode.ACCOUNT_NEED_VERIFICATION_CODE, $"Chúng tôi đã gửi một mã bảo mật về số điện thoại của bạn, vui lòng kiểm tra xác thực mã bảo mật");
                    }

                    var verifyOTPRequest = new UserSecureCodeVerifyRequest
                    {
                        AccountName = requestData.AccountName,
                        SecureCode = requestData.SecudeCode,
                        ServiceID = 103,
                        Type = 1
                    };
                    var verifyOTPResponse = userDAO.SecureCodeVerify(verifyOTPRequest);
                    if (verifyOTPResponse == null || verifyOTPResponse.ResponseCode <= 0)
                    {
                        return responseData.returnData(EResponseCode.VERIFICATION_CODE_INVALID, verifyOTPResponse?.ResponseMessage ?? "Mã xác thực không hợp lệ");
                    }
                }

                var daoReq = new UserForgotPasswordRequest
                {
                    AccountName = requestData.AccountName,
                    ResetMethod = requestData.ResetMethod.ToString()
                };
                var daoRes = userDAO.ForgotPassword(daoReq);

                if (daoRes.ResponseCode <= 0)
                {
                    return responseData.returnData(EResponseCode.FAIL, daoRes.ResponseMessage);
                }

                if (requestData.ResetMethod == UserForgotPasswordMethod.EMAIL)
                {
                    var redisEmailKey = $"ResendEmailForgotPassword_{requestData.AccountName}";
                    var cachedEmail = await cache.StringGetAsync(redisEmailKey);
                    if (!string.IsNullOrEmpty(cachedEmail))
                    {
                        return responseData.returnData(EResponseCode.FAIL, "Vui lòng chờ 60 giây trước khi yêu cầu gửi lại email.");
                    }
                    _ = cache.StringSetAsync(redisEmailKey, "1", TimeSpan.FromSeconds(60));

                    var dataSign = $"{userInfo.Email}|{daoRes.ResetToken}";
                    var sign = Config.GenerateSign(dataSign, Config.GetAppsetting("KeySignEmail"));
                    var link = $"{Config.GetAppsetting("TICKET_WEB_URL").TrimEnd('/')}/dat-lai-mat-khau?u={userInfo.Email}&t={daoRes.ResetToken}&s={sign}";
                    var contact = homePageDAO.GetContact();
                    var stringContact = $"Hotline: {contact.Phone} <br></br> Email: {contact.Email} <br></br> Địa chỉ: {contact.Address}";
                    _ = await sendOTPClient.SendEmail(new ClientRequest.LibraryAPIs.SendEmail()
                    {
                        template_name = "forgot-password-ticket",
                        toEmail = userInfo.Email,
                        variables = new
                        {
                            name = userInfo.Fullname,
                            email = userInfo.Email,
                            link_homepage = Config.GetAppsetting("TICKET_WEB_URL"),
                            link_change_password = link,
                            contact = stringContact
                        }
                    });
                }

                var returnData = new UserForgotPassword_ResponseData
                {
                    UserId = daoRes.UserId,
                    Email = daoRes.Email,
                    Phone = daoRes.Phone,
                    ResetToken = daoRes.ResetToken
                };
                return responseData.returnData(returnData, EResponseCode.SUCCESS, daoRes.ResponseMessage);
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                return responseData;
            }
        }

        public async Task<DataResponsive<UserGenerateToken_ResponseData>> GenerateToken(UserGenerateToken_RequestData requestData)
        {
            var responseData = new DataResponsive<UserGenerateToken_ResponseData>();
            try
            {
                var daoReq = new UserGenerateTokenRequest { UserId = requestData.UserId, ClientIP = requestData.ClientIP, DeviceDetail = requestData.DeviceDetail };
                var daoRes = userDAO.GenerateToken(daoReq);

                if (!string.IsNullOrEmpty(daoRes.AccessToken))
                {
                    var returnData = new UserGenerateToken_ResponseData { AccessToken = daoRes.AccessToken };
                    responseData.returnData(returnData, EResponseCode.SUCCESS);
                }
                else
                {
                    responseData.returnData(EResponseCode.FAIL, "Lỗi sinh Token");
                }
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                return responseData;
            }
        }

        public async Task<DataResponsive<UserGetAccountInfo_ResponseData>> GetAccountInfo(UserGetAccountInfo_RequestData requestData)
        {
            var responseData = new DataResponsive<UserGetAccountInfo_ResponseData>();
            try
            {
                var daoReq = new UserGetAccountInfoRequest { UserId = requestData.UserId, Username = requestData.Username };
                var daoRes = userDAO.GetAccountInfo(daoReq);

                if (daoRes.ResponseCode > 0)
                {
                    var returnData = new UserGetAccountInfo_ResponseData
                    {
                        UserID = daoRes.UserId,
                        UserCode = daoRes.UserCode,
                        FullName = daoRes.Fullname,
                        Email = daoRes.Email,
                        Phone = daoRes.Phone,
                        DoB = daoRes.DoB,
                        CreateAt = daoRes.CreateAt,
                        Gender = daoRes.Gender
                    };
                    responseData.returnData(returnData, EResponseCode.SUCCESS, daoRes.ResponseMessage);
                }
                else
                {
                    responseData.returnData(EResponseCode.FAIL, daoRes.ResponseMessage);
                }
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                return responseData;
            }
        }

        public async Task<DataResponsive> LogLogin(UserLogLogin_RequestData requestData)
        {
            var responseData = new DataResponsive();
            try
            {
                var daoReq = new UserLogLoginRequest { Username = requestData.Username, ClientIP = requestData.ClientIP, DeviceDetail = requestData.DeviceDetail, ResponseCode = requestData.ResponseCode, ResponseMessage = requestData.ResponseMessage, AccessTokenID = requestData.AccessTokenID };
                userDAO.LogLogin(daoReq);
                responseData.returnData(EResponseCode.SUCCESS, "Log recorded");
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                return responseData;
            }
        }

        public async Task<DataResponsive<UserSecureBase_ResponseData>> Register(UserRegister_RequestData requestData)
        {
            var responseData = new DataResponsive<UserSecureBase_ResponseData>();
            var returnData = new UserSecureBase_ResponseData();
            var req_id = returnData.RequestID = requestData.GetRequestID();
            try
            {
                var checkExist = userDAO.CheckExists(new UserCheckExistsRequest { Phone = requestData.Phone });
                if (checkExist.ResponseCode <= 0)
                {
                    responseData.returnData(checkExist.ResponseCode, checkExist.ResponseMessage);
                    return responseData;
                }
                TimeSpan? redisExpiry = null;
                var redisKey = $"{requestData.Phone}_SendOTPRegister";
                var objOTPReg = new RedisObj_SendOTP();
                var dataSign = $"";
                switch (requestData.Step)
                {
                    case 1:
                        #region Gửi OTP
                        var cachedGet_Resp = await cache.StringGetAsync(redisKey);
                        if (!string.IsNullOrEmpty(cachedGet_Resp))
                        {
                            NLogLogger.LogInfo($"cachedGet_Resp({redisKey}): {cachedGet_Resp}");
                            objOTPReg = cachedGet_Resp.StringToObject<RedisObj_SendOTP>();
                            if (objOTPReg.TimeFirstSendOTP.HasValue && objOTPReg.TimeFirstSendOTP.Value.AddDays(1) > DateTime.Now)
                            {
                                if (objOTPReg.CountSent >= Convert.ToInt32(Config.GetAppsetting("MaxSendOTPPer24h", "3")))
                                {
                                    responseData.returnData(EResponseCode.OTP_EXCEEDS_DAILY_LIMIT);
                                    NLogLogger.LogInfo($"responseData: {responseData.ObjectToString()}");
                                    return responseData;
                                }
                            }
                        }

                        var secureCoreCreate = userDAO.SecureCodeCreate(new UserSecureCodeCreateRequest()
                        {
                            AccountName = requestData.Phone,
                            FeeSMS = 0,
                            NotifyType = 1,
                            ServiceID = 2,
                            Type = 1
                        });
                        if (secureCoreCreate.ResponseCode <= 0)
                        {
                            responseData.returnData(EResponseCode.FAIL, secureCoreCreate.ResponseMessage);
                            NLogLogger.LogInfo($"responseData: {responseData.ObjectToString()}");
                            return responseData;
                        }
                        var phone = requestData.Phone.StartsWith("0") ? "84" + requestData.Phone.Substring(1) : requestData.Phone;
                        var templateID = Config.GetAppsetting("SEND_ZALO_OTP_TEMPLATE_ID");
                        _ = await sendOTPClient.SendZaloOTP(new ClientRequest.LibraryAPIs.SendZaloOTP()
                        {
                            phone = phone,
                            template_id = templateID,
                            template_data = new
                            {
                                otp = secureCoreCreate.SecureCode
                            }
                        });

                        objOTPReg.CountSent += 1;
                        if (objOTPReg.TimeFirstSendOTP.HasValue)
                        {
                            redisExpiry = objOTPReg.TimeFirstSendOTP.Value.AddDays(1) - DateTime.Now;
                        }
                        else
                        {
                            redisExpiry = TimeSpan.FromDays(1);
                            objOTPReg.TimeFirstSendOTP = DateTime.Now;
                        }
                        var redisValue = objOTPReg.ObjectToString();
                        _ = cache.StringSetAsync(redisKey, redisValue, redisExpiry);
                        dataSign = $"{req_id}{requestData.Phone}2Register";
                        returnData.SignNextStep = Config.GenerateSign(dataSign, Config.GetAppsetting("KeySignNextStep"));
                        responseData.returnData(returnData, EResponseCode.ACCOUNT_NEED_VERIFICATION_CODE,
                            $"Chúng tôi đã gửi một mã bảo mật về số điện thoại của bạn, vui lòng kiểm tra xác thực mã bảo mật");
                        NLogLogger.LogInfo($"responseData: {responseData}");
                        return responseData;
                        #endregion
                    case 2:
                        cachedGet_Resp = await cache.StringGetAsync(redisKey);
                        if (string.IsNullOrEmpty(cachedGet_Resp))
                        {
                            responseData.returnData(EResponseCode.VERIFICATION_CODE_INVALID, "Mã xác thực không hợp lệ hoặc hết hạn");
                            NLogLogger.LogInfo($"responseData: {responseData.ObjectToString()}");
                            return responseData;
                        }

                        var verifyOTPResponse = userDAO.SecureCodeVerify(new UserSecureCodeVerifyRequest
                        {
                            AccountName = requestData.Phone,
                            SecureCode = requestData.OTPCode,
                            ServiceID = 2,
                            Type = 1
                        });
                        if (verifyOTPResponse == null || verifyOTPResponse.ResponseCode <= 0)
                        {
                            return responseData.returnData(EResponseCode.VERIFICATION_CODE_INVALID, verifyOTPResponse?.ResponseMessage ?? "Mã xác thực không hợp lệ");
                        }

                        dataSign = $"{req_id}{requestData.Phone}3Register";
                        returnData.SignNextStep = Config.GenerateSign(dataSign, Config.GetAppsetting("KeySignNextStep"));
                        responseData.returnData(returnData, EResponseCode.SUCCESS);
                        NLogLogger.LogInfo($"responseData: {responseData}");
                        return responseData;
                    case 3:
                        var userCode = Guid.NewGuid().ToString();
                        var passEncrypt = await securityClient.EncryptPassword(new ClientRequest.LibraryAPIs.EncryptPassword()
                        {
                            Password = Encrypt.MD5(requestData.PasswordHash),
                            ServiceName = Config.GetAppsetting("ServiceNameEncryptPassword", "Ticket"),
                            UserName = userCode
                        });
                        var daoReq = new UserRegisterRequest
                        {
                            UserCode = userCode,
                            Email = requestData.Email,
                            Phone = requestData.Phone,
                            PasswordHash = passEncrypt,
                            Fullname = requestData.Fullname,
                            DoB = requestData.DoB,
                            Gender = requestData.Gender
                        };
                        var daoRes = userDAO.Register(daoReq);

                        if (daoRes.ResponseCode <= 0)
                        {
                            var des = daoRes.ResponseCode switch
                            {
                                -101 => "Mã xác thực không hợp lệ hoặc hết hạn",
                                -46 => "Số điện thoại đã tồn tại",
                                -41 => "Email đã tồn tại",
                                -10 => "Định dạng Email không hợp lệ",
                                -11 => "Định dạng SĐT không hợp lệ",
                                -99 => "Hệ thống đang bận, vui lòng thử lại sau",
                                _ => daoRes.ResponseMessage
                            };
                            return responseData.returnData(EResponseCode.FAIL, des);
                        }

                        if (!string.IsNullOrEmpty(daoRes.VerifyToken))
                        {
                            var fullname = requestData.Fullname;
                            var link = $"{Config.GetAppsetting("TICKET_WEB_URL").TrimEnd('/')}/xac-thuc-email?t={daoRes.VerifyToken}";
                            var contact = homePageDAO.GetContact();
                            var stringContact = $"Hotline: {contact.Phone} <br></br> Email: {contact.Email} <br></br> Địa chỉ: {contact.Address}";
                            _ = sendOTPClient.SendEmail(new ClientRequest.LibraryAPIs.SendEmail()
                            {
                                template_name = "register-ticket",
                                toEmail = requestData.Email,
                                variables = new
                                {
                                    name = fullname,
                                    email = requestData.Email,
                                    link_homepage = Config.GetAppsetting("TICKET_WEB_URL"),
                                    link_verify = link,
                                    contact = stringContact
                                }
                            });
                        }

                        responseData.returnData(EResponseCode.SUCCESS, daoRes.ResponseMessage);
                        return responseData;
                    default:
                        responseData.returnData(EResponseCode.FAIL, "Có lỗi xảy ra, vui lòng thử lại sau");
                        return responseData;

                }
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                return responseData;
            }
        }

        public async Task<DataResponsive> ResetPassword(UserResetPassword_RequestData requestData)
        {
            var responseData = new DataResponsive();
            try
            {
                if (string.IsNullOrEmpty(requestData.NewPassword))
                {
                    responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
                    NLogLogger.LogInfo($"responseData: {responseData.ObjectToString()}");
                    return responseData;
                }
                var userInfo = userDAO.GetAccountInfo(new UserGetAccountInfoRequest { Username = requestData.Username });
                if (userInfo == null)
                {
                    responseData.returnData(EResponseCode.FAIL, "Tài khoản không tồn tại");
                    NLogLogger.LogInfo($"responseData: {responseData.ObjectToString()}");
                    return responseData;
                }
                var passMD5 = Encrypt.MD5(requestData.NewPassword);
                var passEncrypt = await securityClient.EncryptPassword(new ClientRequest.LibraryAPIs.EncryptPassword()
                {
                    Password = passMD5,
                    ServiceName = Config.GetAppsetting("ServiceNameEncryptPassword", "Ticket"),
                    UserName = userInfo.UserCode
                });
                var daoReq = new UserResetPasswordRequest { UserId = userInfo.UserId, NewPassword = passEncrypt, ResetToken = requestData.ResetToken };
                var daoRes = userDAO.ResetPassword(daoReq);

                if (daoRes.ResponseCode > 0)
                {
                    responseData.returnData(EResponseCode.SUCCESS, daoRes.ResponseMessage);
                }
                else
                {
                    responseData.returnData(EResponseCode.FAIL, daoRes.ResponseMessage);
                }
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                return responseData;
            }
        }

        public async Task<DataResponsive> UpdateProfile(UserUpdateProfile_RequestData requestData)
        {
            var responseData = new DataResponsive();
            try
            {
                var daoReq = new UserUpdateProfileRequest { UserId = requestData.UserId, Fullname = requestData.Fullname, Email = requestData.Email, DoB = requestData.DoB, Gender = requestData.Gender };
                var daoRes = userDAO.UpdateProfile(daoReq);

                if (daoRes.ResponseCode > 0)
                {
                    responseData.returnData(EResponseCode.SUCCESS, daoRes.ResponseMessage);
                }
                else
                {
                    responseData.returnData(EResponseCode.FAIL, daoRes.ResponseMessage);
                }
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                return responseData;
            }
        }

        public async Task<DataResponsive<CheckTokenValid_ResponseData>> CheckTokenValid(CheckTokenValid_RequestData requestData)
        {
            var responseData = new DataResponsive<CheckTokenValid_ResponseData>();
            try
            {
                var daoReq = new CheckTokenValidRequest { AccessToken = requestData.AccessToken, DeviceDetail = requestData.DeviceDetail };
                var daoRes = userDAO.CheckTokenValid(daoReq);

                if (daoRes.ResponseCode > 0)
                {
                    var returnData = new CheckTokenValid_ResponseData { UserId = daoRes.UserId, Fullname = daoRes.Fullname, Email = daoRes.Email, Phone = daoRes.Phone };
                    responseData.returnData(returnData, EResponseCode.SUCCESS, daoRes.ResponseMessage);
                }
                else
                {
                    responseData.returnData(EResponseCode.FAIL, daoRes.ResponseMessage);
                }
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                return responseData;
            }
        }

        public async Task<DataResponsive> VerifyEmail(UserVerifyEmail_RequestData requestData)
        {
            var responseData = new DataResponsive();
            try
            {
                var daoReq = new UserVerifyEmailRequest { TokenValue = requestData.TokenValue };
                var daoRes = userDAO.VerifyEmail(daoReq);

                if (daoRes.ResponseCode > 0)
                {
                    responseData.returnData(EResponseCode.SUCCESS, daoRes.ResponseMessage);
                }
                else
                {
                    responseData.returnData(EResponseCode.FAIL, daoRes.ResponseMessage);
                }
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                return responseData;
            }
        }

        public async Task<DataResponsive> ResendVerifyEmail(UserResendVerifyEmail_RequestData requestData)
        {
            var responseData = new DataResponsive();
            try
            {
                var userInfo = userDAO.GetAccountInfo(new UserGetAccountInfoRequest { Username = requestData.AccountName });
                if (userInfo.ResponseCode <= 0)
                {
                    responseData.returnData(EResponseCode.FAIL, "Tài khoản không tồn tại");
                    NLogLogger.LogInfo($"userInfo: {userInfo.ObjectToString()}");
                    return responseData;
                }
                if (userInfo.UserStatus == 1)
                {
                    responseData.returnData(EResponseCode.FAIL, "Tài khoản đã được kích hoạt");
                    NLogLogger.LogInfo($"userInfo: {userInfo.ObjectToString()}");
                    return responseData;
                }
                var redisKey = $"ResendEmailVerify_{userInfo.Email}";
                var cachedGet_Resp = await cache.StringGetAsync(redisKey);
                if (!string.IsNullOrEmpty(cachedGet_Resp))
                {
                    responseData.returnData(EResponseCode.FAIL, "Bạn vui lòng chờ 60 giây để yêu cầu gửi lại Email");
                    return responseData;
                }

                var daoReq = new UserResendVerifyEmailRequest { Email = userInfo.Email };
                var daoRes = userDAO.ResendVerifyEmail(daoReq);

                if (daoRes.ResponseCode > 0)
                {
                    var fullname = userInfo.Fullname;
                    var link = $"{Config.GetAppsetting("TICKET_WEB_URL").TrimEnd('/')}/xac-thuc-email?t={daoRes.VerifyToken}";
                    var contact = homePageDAO.GetContact();
                    var stringContact = $"Hotline: {contact.Phone} <br></br> Email: {contact.Email} <br></br> Địa chỉ: {contact.Address}";

                    _ = await sendOTPClient.SendEmail(new ClientRequest.LibraryAPIs.SendEmail()
                    {
                        template_name = "register-ticket",
                        toEmail = userInfo.Email,
                        variables = new
                        {
                            name = fullname,
                            email = userInfo.Email,
                            link_homepage = Config.GetAppsetting("TICKET_WEB_URL"),
                            link_verify = link,
                            contact = stringContact
                        }
                    });

                    _ = cache.StringSetAsync(redisKey, "1", TimeSpan.FromSeconds(60));
                    responseData.returnData(EResponseCode.SUCCESS, "Đã gửi lại email xác thực thành công.");
                }
                else
                {
                    responseData.returnData(EResponseCode.FAIL, daoRes.ResponseMessage);
                }
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                return responseData;
            }
        }

        public async Task<DataResponsive> ResendOTP(UserResendOTP_RequestData requestData)
        {
            var responseData = new DataResponsive();
            try
            {
                // Kiểm tra tài khoản tồn tại
                if (requestData.ServiceID != 2)
                {
                    var userInfo = userDAO.GetAccountInfo(new UserGetAccountInfoRequest { Username = requestData.AccountName });
                    if (userInfo.ResponseCode <= 0)
                    {
                        responseData.returnData(EResponseCode.FAIL, "Tài khoản không tồn tại");
                        NLogLogger.LogInfo($"ResendOTP - userInfo: {userInfo.ObjectToString()}");
                        return responseData;
                    }
                }

                // Rate limit check bằng Redis
                var redisKeySuffix = requestData.ServiceID == 2 ? "SendOTPRegister" : "SendOTPForgotPassword";
                var redisKey = $"{requestData.AccountName}_{redisKeySuffix}";
                TimeSpan? redisExpiry = null;
                var objOTPReg = new RedisObj_SendOTP();

                var cachedGet_Resp = await cache.StringGetAsync(redisKey);
                if (!string.IsNullOrEmpty(cachedGet_Resp))
                {
                    NLogLogger.LogInfo($"ResendOTP - cachedGet_Resp({redisKey}): {cachedGet_Resp}");
                    objOTPReg = cachedGet_Resp.StringToObject<RedisObj_SendOTP>();
                    if (objOTPReg.TimeFirstSendOTP.HasValue && objOTPReg.TimeFirstSendOTP.Value.AddDays(1) > DateTime.Now)
                    {
                        if (objOTPReg.CountSent >= Convert.ToInt32(Config.GetAppsetting("MaxSendOTPPer24h", "3")))
                        {
                            responseData.returnData(EResponseCode.OTP_EXCEEDS_DAILY_LIMIT);
                            NLogLogger.LogInfo($"ResendOTP - responseData: {responseData.ObjectToString()}");
                            return responseData;
                        }
                    }
                }

                // Tạo OTP mới
                var createOTPrequest = new UserSecureCodeCreateRequest
                {
                    AccountName = requestData.AccountName,
                    FeeSMS = 0,
                    NotifyType = 1,
                    ServiceID = requestData.ServiceID,
                    Type = 1
                };
                var createOTPResponse = userDAO.SecureCodeCreate(createOTPrequest);
                if (createOTPResponse.ResponseCode <= 0)
                {
                    responseData.returnData(EResponseCode.FAIL, "Có lỗi trong quá trình tạo mã bảo mật. Vui lòng quay lại sau");
                    NLogLogger.LogInfo($"ResendOTP - createOTPResponse: {createOTPResponse.ObjectToString()}");
                    return responseData;
                }

                // Gửi OTP qua Zalo
                var phone = requestData.AccountName.StartsWith("0") ? "84" + requestData.AccountName.Substring(1) : requestData.AccountName;
                var templateID = Config.GetAppsetting("SEND_ZALO_OTP_TEMPLATE_ID");
                _ = await sendOTPClient.SendZaloOTP(new ClientRequest.LibraryAPIs.SendZaloOTP()
                {
                    phone = phone,
                    template_id = templateID,
                    template_data = new
                    {
                        otp = createOTPResponse.SecureCode
                    }
                });

                // Cập nhật Redis counter
                objOTPReg.CountSent += 1;
                if (objOTPReg.TimeFirstSendOTP.HasValue)
                {
                    redisExpiry = objOTPReg.TimeFirstSendOTP.Value.AddDays(1) - DateTime.Now;
                }
                else
                {
                    redisExpiry = TimeSpan.FromDays(1);
                    objOTPReg.TimeFirstSendOTP = DateTime.Now;
                }
                var redisValue = objOTPReg.ObjectToString();
                _ = cache.StringSetAsync(redisKey, redisValue, redisExpiry);

                responseData.returnData(EResponseCode.SUCCESS, "Đã gửi lại mã OTP thành công");
                NLogLogger.LogInfo($"ResendOTP - Success for {requestData.AccountName}, ServiceID: {requestData.ServiceID}");
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                return responseData;
            }
        }
    }
}

