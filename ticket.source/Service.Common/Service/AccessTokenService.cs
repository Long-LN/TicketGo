using DataAccess.Ticket.DAO;
using Lib.Redis;
using Lib.Utils;
using Lib.Utils.Enum;
using Lib.Utils.Extentions;
using Lib.Utils.Models;
using Microsoft.IdentityModel.Tokens;
using Services.Common.IService;
using Services.Common.Models;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Services.Common.Service
{
    public class AccessTokenService : IAccessTokenService
    {
        private readonly IServiceRedis redis;
        private readonly IUserDAO userDAO;

        public AccessTokenService(IServiceRedis redis, IUserDAO userDAO)
        {
            this.redis = redis;
            this.userDAO = userDAO;
        }
        public async Task<DataResponsive> CheckAccessToken(CheckAccessToken_RequestData requestData)
        {
            await Task.Yield();
            var responseData = new DataResponsive();
            try
            {
                if (string.IsNullOrEmpty(requestData.AccessToken)
                    || string.IsNullOrEmpty(requestData.DeviceDetail)
                    || requestData.UserID <= 0)
                {
                    return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
                }

                var userInfo = userDAO.GetAccountInfo(new DataAccess.Ticket.DTO.UserGetAccountInfoRequest
                {
                    UserId = requestData.UserID,
                });
                if (userInfo.ResponseCode <= 0)
                {
                    responseData.returnData(EResponseCode.FAIL, "Tài khoản không tồn tại");
                    NLogLogger.LogInfo($"userInfo: {userInfo.ObjectToString()}");
                    return responseData;
                }
                if (userInfo.UserStatus != 1)
                {
                    responseData.returnData(EResponseCode.FAIL, "Tài khoản chưa được kích hoạt hoặc đã bị khóa");
                    NLogLogger.LogInfo($"userInfo: {userInfo.ObjectToString()}");
                    return responseData;
                }

                var redisKey = string.Format("{0}:{1}:{2}", RedisObj_AccessToken.RedisKeyConfig_AccessToken, requestData.UserID, requestData.AccessToken);
                var redisValue = string.Empty;

                var cachedGet_Resp = string.Empty;
                var accessTokenObj = new RedisObj_AccessToken();
                cachedGet_Resp = await redis.StringGetAsync(redisKey);
                if (string.IsNullOrEmpty(cachedGet_Resp))
                {
                    responseData.returnData(EResponseCode.ACCESSTOKEN_EXPIRED);
                    return responseData;
                }

                accessTokenObj = cachedGet_Resp.StringToObject<RedisObj_AccessToken>();
                if (accessTokenObj is null || string.IsNullOrEmpty(accessTokenObj.AccessToken) || accessTokenObj.UserID <= 0 || !requestData.DeviceDetail.Equals(accessTokenObj.DeviceDetail, StringComparison.OrdinalIgnoreCase))
                {
                    responseData.returnData(EResponseCode.ACCESSTOKEN_INVALID);
                    return responseData;
                }
                responseData.returnData(EResponseCode.SUCCESS, "AccessToken hợp lệ!");
                _ = InsertUpdateAccessToken(requestData);
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                return responseData;
            }
        }
        public async Task<DataResponsive> InsertUpdateAccessToken(CheckAccessToken_RequestData requestData)
        {
            await Task.Yield();
            var responseData = new DataResponsive();
            try
            {
                if (string.IsNullOrEmpty(requestData.AccessToken)
                    || string.IsNullOrEmpty(requestData.DeviceDetail)
                    || requestData.UserID <= 0)
                {
                    return responseData.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
                }
                var redisKey = string.Format("{0}:{1}:{2}", RedisObj_AccessToken.RedisKeyConfig_AccessToken, requestData.UserID, requestData.AccessToken);
                var redisValue = string.Empty;
                TimeSpan? redisExpiry = null;

                var cachedSet_Resp = false;
                var accessTokenExpirationTime = Config.GetTimestamp(30, 0, 0, 0); // 30 days
                var accessTokenObj = new RedisObj_AccessToken { UserID = requestData.UserID, AccessToken = requestData.AccessToken, DeviceDetail = requestData.DeviceDetail };
                redisValue = Newtonsoft.Json.JsonConvert.SerializeObject(accessTokenObj, new Newtonsoft.Json.JsonSerializerSettings() { NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore });
                redisExpiry = TimeSpan.FromDays(30); // set thời gian hết hạn của AccessToken
                cachedSet_Resp = await redis.StringSetAsync(redisKey, redisValue, redisExpiry);
                NLogLogger.LogInfo($"InsertUpdateAccessToken -> redisKey: {redisKey} | redisValue: {redisValue} | cachedSet_Resp: {cachedSet_Resp}");
                responseData.returnData(EResponseCode.SUCCESS);
                return responseData;
            }
            catch (Exception ex)
            {
                NLogLogger.PublishException(ex);
                responseData.returnData(EResponseCode.EXCEPTION);
                return responseData;
            }
        }

        public async Task<string> GenerateJwtToken(CheckAccessToken_RequestData requestData)
        {
            var jwtSettings = Config.configuration.GetSection("Jwt");
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, requestData.UserID.ToString()),
                new Claim("AccessToken", requestData.AccessToken),
                new Claim("DeviceDetail", requestData.DeviceDetail),
            };

            var token = new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                claims: claims,
                expires: DateTime.Now.AddMinutes(double.Parse(jwtSettings["DurationInMinutes"]!)),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
