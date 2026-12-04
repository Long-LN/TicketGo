using DataAccess.Ticket.DTO;
using Lib.Utils;
using Lib.Utils.Enum;
using Microsoft.Extensions.Configuration;
using Model.HomePage;
using System.Text.RegularExpressions;

namespace Service.HomePage.Service;

public sealed partial class LocalCustomerAuthService
{
    public async Task<DataResponsive<LocalCustomerProfileDetails>> GetProfileAsync(int userId, string sessionId, CancellationToken cancellationToken)
    {
        var response = new DataResponsive<LocalCustomerProfileDetails>();
        if (!configuration.GetValue<bool>("Ticket:Local:Enabled") || userId <= 0 || !Guid.TryParseExact(sessionId, "D", out _))
            return response.returnData(EResponseCode.ACCESSTOKEN_INVALID);
        try
        {
            var profile = await dao.GetProfileAsync(userId, sessionId, cancellationToken);
            if (profile == null || profile.UserId != userId) return response.returnData(EResponseCode.ACCESSTOKEN_INVALID);
            return response.returnData(new LocalCustomerProfileDetails
            {
                UserId = profile.UserId, Fullname = profile.Fullname, Email = profile.Email, Phone = profile.Phone,
                DoB = profile.DoB, Gender = profile.Gender, MaxTicketPerOrder = profile.MaxTicketPerOrder,
                ExpiresAtUtc = DateTime.SpecifyKind(profile.ExpiresAtUtc, DateTimeKind.Utc)
            }, EResponseCode.SUCCESS);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception) { return response.returnData(EResponseCode.EXCEPTION, "Chưa tải được hồ sơ. Vui lòng thử lại sau."); }
    }

    public async Task<DataResponsive> UpdateProfileAsync(int userId, string sessionId, LocalCustomerProfileUpdate request, CancellationToken cancellationToken)
    {
        var response = new DataResponsive();
        if (!configuration.GetValue<bool>("Ticket:Local:Enabled") || userId <= 0 || !Guid.TryParseExact(sessionId, "D", out _))
            return response.returnData(EResponseCode.ACCESSTOKEN_INVALID);
        if (request == null) return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID);
        var name = request.Fullname?.Trim(); var email = request.Email?.Trim().ToLowerInvariant(); var phone = request.Phone?.Trim();
        if (string.IsNullOrWhiteSpace(name) || name.Length > 50 || string.IsNullOrWhiteSpace(email) || email.Length > 100
            || !Regex.IsMatch(email, @"^[^\s@]+@[^\s@]+\.[^\s@]+$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100))
            || string.IsNullOrWhiteSpace(phone) || !Regex.IsMatch(phone, @"^(?:0|\+84)[0-9]{9,10}$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100))
            || request.DoB?.Date > DateTime.UtcNow.AddHours(7).Date || request.Gender > 2)
            return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Kiểm tra họ tên (tối đa 50 ký tự), email, số điện thoại, ngày sinh và giới tính.");
        if (phone.StartsWith("+84", StringComparison.Ordinal)) phone = "0" + phone[3..];
        try
        {
            var result = await dao.UpdateProfileAsync(new LocalCustomerProfileWrite
            {
                UserId = userId, SessionId = sessionId, Fullname = name, Email = email, Phone = phone,
                DoB = request.DoB?.Date, Gender = request.Gender
            }, cancellationToken);
            return response.returnData(result.Code, result.Message);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception) { return response.returnData(EResponseCode.EXCEPTION, "Chưa xác nhận được cập nhật hồ sơ. Vui lòng tải lại để kiểm tra."); }
    }

    public async Task<DataResponsive> ChangePasswordAsync(int userId, string sessionId, LocalCustomerPasswordChange request, CancellationToken cancellationToken)
    {
        var response = new DataResponsive();
        if (!configuration.GetValue<bool>("Ticket:Local:Enabled") || userId <= 0 || !Guid.TryParseExact(sessionId, "D", out _))
            return response.returnData(EResponseCode.ACCESSTOKEN_INVALID);
        if (request == null || string.IsNullOrEmpty(request.CurrentPassword) || request.CurrentPassword.Length > 128
            || string.IsNullOrEmpty(request.NewPassword) || request.NewPassword.Length < 8 || request.NewPassword.Length > 128
            || request.NewPassword != request.ConfirmPassword || request.NewPassword == request.CurrentPassword)
            return response.returnData(EResponseCode.INPUT_EMPTY_OR_INVALID, "Nhập mật khẩu hiện tại và mật khẩu mới khác mật khẩu cũ, từ 8 đến 128 ký tự; xác nhận phải khớp.");
        try
        {
            var credential = await dao.GetOwnCredentialAsync(userId, sessionId, cancellationToken);
            if (credential == null || credential.UserId != userId || !LocalCustomerPassword.Verify(request.CurrentPassword, credential.PasswordHash))
                return response.returnData(EResponseCode.FAIL, "Mật khẩu hiện tại hoặc phiên đăng nhập không hợp lệ.");
            var result = await dao.ChangePasswordAsync(userId, sessionId, credential.PasswordHash, LocalCustomerPassword.Hash(request.NewPassword), cancellationToken);
            return response.returnData(result.Code, result.Message);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception) { return response.returnData(EResponseCode.EXCEPTION, "Chưa xác nhận được đổi mật khẩu. Vui lòng đăng nhập lại để kiểm tra trước khi thử tiếp."); }
    }
}
