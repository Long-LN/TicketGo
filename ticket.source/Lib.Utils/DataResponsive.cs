using System;
using System.Collections.Generic;
using System.Text;
using Lib.Utils.Enum;
using Lib.Utils.Models;
using Newtonsoft.Json;

namespace Lib.Utils
{
    public class DataResponsive : DataResponsive<EmptyObject>
    {
        public DataResponsive returnData(ResponseData res)
        {
            this.ResponseCode = res.ResponseCode;
            this.Description = res.Description;
            this.Extend = res.Extend;
            this.Status = this.ResponseCode == EResponseCode.SUCCESS.Id ? true : false;
            return this;
        }
        public DataResponsive returnData(EResponseCode maLoi, string moTa = "", string thongTinMoRong = "")
        {
            this.Data = default;
            this.Status = maLoi.Id == EResponseCode.SUCCESS.Id ? true : false;
            this.ResponseCode = maLoi.Id;
            this.Description = string.IsNullOrEmpty(moTa) ? maLoi.Name : moTa;
            this.Extend = thongTinMoRong;
            return this;
        }

        public DataResponsive returnData(int code, string moTa = "", string thongTinMoRong = "")
        {
            this.Data = default;
            this.Status = code == EResponseCode.SUCCESS.Id ? true : false;
            this.ResponseCode = code;
            this.Description = moTa;
            this.Extend = thongTinMoRong;
            return this;
        }
    }

    public class DataResponsive<TypeDataResult> : ResponseData
    {
        /// <summary>
        /// Trạng thái Response. Chỉ = true khi ResponseCode = 1 (Thành Công)
        /// </summary>
        public bool Status { get; set; }
        /// <summary>
        /// Dữ liệu được trả về nếu có
        /// </summary>
        public TypeDataResult Data { get; set; }

        public DataResponsive<TypeDataResult> returnData(TypeDataResult obj, EResponseCode maLoi, string moTa = "", string thongTinMoRong = "")
        {
            this.Data = obj == null ? default : obj;
            this.Status = maLoi.Id == EResponseCode.SUCCESS.Id ? true : false;
            this.ResponseCode = maLoi.Id;
            this.Description = string.IsNullOrEmpty(moTa) ? maLoi.Name : moTa;
            this.Extend = thongTinMoRong;
            return this;
        }

        public DataResponsive<TypeDataResult> returnData(EResponseCode maLoi, string moTa = "", string thongTinMoRong = "")
        {
            this.Data = default;
            this.Status = maLoi.Id == EResponseCode.SUCCESS.Id ? true : false;
            this.ResponseCode = maLoi.Id;
            this.Description = string.IsNullOrEmpty(moTa) ? maLoi.Name : moTa;
            this.Extend = thongTinMoRong;
            return this;
        }

        /// <summary>
        /// Trả data không sử dụng Enumeration. Status = true nếu code = 1 (EResponseCode.SUCCESS.Id = 1)
        /// </summary>
        /// <param name="obj"></param>
        /// <param name="code"></param>
        /// <param name="mota"></param>
        /// <param name="thongTinMoRong"></param>
        /// <returns></returns>
        public DataResponsive<TypeDataResult> returnData(TypeDataResult obj, int code, string mota = "", string thongTinMoRong = "")
        {
            if (code != EResponseCode.EXCEPTION.Id)
            {
                this.Data = obj == null ? default : obj;
                this.Status = code == EResponseCode.SUCCESS.Id ? true : false;
                this.ResponseCode = code;
                this.Description = mota;
                this.Extend = thongTinMoRong;
                return this;
            }
            else
            {
                this.Data = obj == null ? default : obj;
                this.Status = false;
                this.ResponseCode = code;
                this.Description = string.IsNullOrEmpty(mota) ? EResponseCode.EXCEPTION.Name : mota;
                this.Extend = thongTinMoRong;
                return this;
            }
            ;
        }

        public DataResponsive<TypeDataResult> returnData(int code, string moTa = "", string thongTinMoRong = "")
        {
            this.Data = default;
            this.Status = code == EResponseCode.SUCCESS.Id ? true : false;
            this.ResponseCode = code;
            this.Description = moTa;
            this.Extend = thongTinMoRong;
            return this;
        }

        public DataResponsive<TypeDataResult> returnData(TypeDataResult obj)
        {
            this.Data = obj == null ? default : obj;
            this.Status = this.ResponseCode == EResponseCode.SUCCESS.Id ? true : false;
            return this;
        }

        public DataResponsive<TypeDataResult> returnData(ResponseData res)
        {
            return returnData(default, res);
        }

        public DataResponsive<TypeDataResult> returnData(TypeDataResult obj, ResponseData res)
        {
            this.Data = obj == null ? default : obj;
            this.ResponseCode = res.ResponseCode;
            this.Description = res.Description;
            this.Extend = res.Extend;
            this.Status = this.ResponseCode == EResponseCode.SUCCESS.Id ? true : false;
            return this;
        }

        public override string ToString()
        {
            return JsonConvert.SerializeObject(this);
        }
    }
}
