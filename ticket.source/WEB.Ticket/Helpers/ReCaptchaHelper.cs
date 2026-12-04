using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Lib.Utils;

namespace WEB.Ticket.Helpers
{
    public class ReCaptchaResponse
    {
        [JsonProperty("success")]
        public bool Success { get; set; }

        [JsonProperty("score")]
        public float Score { get; set; }

        [JsonProperty("action")]
        public string Action { get; set; }
    }

    public static class ReCaptchaHelper
    {
        public static async Task<bool> VerifyToken(string token)
        {
            var secretKey = Config.configuration["ReCaptcha:SecretKey"];
            if (string.IsNullOrEmpty(secretKey))
                return true; // Bypass if not configured or in dev

            if (string.IsNullOrEmpty(token))
                return false;

            using (var client = new HttpClient())
            {
                var response = await client.PostAsync($"https://www.google.com/recaptcha/api/siteverify?secret={secretKey}&response={token}", null);
                if (response.IsSuccessStatusCode)
                {
                    var jsonString = await response.Content.ReadAsStringAsync();
                    NLogLogger.LogInfo($"jsonString: {jsonString}");
                    var reCaptchaResponse = JsonConvert.DeserializeObject<ReCaptchaResponse>(jsonString);
                    // Google v3 returns score (0.0 to 1.0). 0.5 is a somewhat standard threshold.
                    return reCaptchaResponse != null && reCaptchaResponse.Success && reCaptchaResponse.Score >= 0.5f;
                }
            }
            return false;
        }
    }
}
