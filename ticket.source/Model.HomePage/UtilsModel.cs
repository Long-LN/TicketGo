using System;
using System.Collections.Generic;
using System.Text;

namespace Model.HomePage
{
    public class RedisObj_SendOTP
    {
        /// <summary>
        /// tên tài khoản
        /// </summary>
        public string? AccountName { get; set; }
        /// <summary>
        /// Số lần đã hệ thống đã gửi OTP tới sđt
        /// </summary>
        public int CountSent { get; set; }
        /// <summary>
        /// Thời gian gửi OTP lần đầu cho KH
        /// </summary>
        public DateTime? TimeFirstSendOTP { get; set; }
    }
}
