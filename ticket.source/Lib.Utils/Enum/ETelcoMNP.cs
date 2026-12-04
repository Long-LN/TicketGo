using System;
using System.Collections.Generic;
using System.Text;

namespace Lib.Utils.Enum
{
    public class ETelcoVoiceOTP : Enumeration<ETelcoVoiceOTP, int>
    {
        /// <summary>
        /// Vinaphone
        /// </summary>
        public static readonly ETelcoVoiceOTP Vinaphone = new ETelcoVoiceOTP(1, "vina", "Vinaphone");
        /// <summary>
        /// Mobiphone
        /// </summary>
        public static readonly ETelcoVoiceOTP Mobiphone = new ETelcoVoiceOTP(2, "mobi", "Mobiphone");
        /// <summary>
        /// Viettel
        /// </summary>
        public static readonly ETelcoVoiceOTP Viettel = new ETelcoVoiceOTP(3, "vtel", "Viettel");
        /// <summary>
        /// Khác
        /// </summary>
        public static readonly ETelcoVoiceOTP Other = new ETelcoVoiceOTP(0, "other", "Khác");
        /* Thêm enum tại đây */
        public ETelcoVoiceOTP(int id, string name, string description) : base(id, name, description)
        {
        }
    }

    public class ETelcoSMSOTP : Enumeration<ETelcoSMSOTP, int>
    {
        /// <summary>
        /// Vinaphone
        /// </summary>
        public static readonly ETelcoSMSOTP GPC = new ETelcoSMSOTP(1, "VINAPHONE", "Vinaphone");
        /// <summary>
        /// Mobiphone
        /// </summary>
        public static readonly ETelcoSMSOTP VMS = new ETelcoSMSOTP(2, "MOBIFONE", "Mobiphone");
        /// <summary>
        /// Viettel
        /// </summary>
        public static readonly ETelcoSMSOTP VTEL = new ETelcoSMSOTP(3, "VIETTEL", "Viettel");
        /// <summary>
        /// Vietnammobile
        /// </summary>
        public static readonly ETelcoSMSOTP VNM = new ETelcoSMSOTP(6, "VNM", "Vietnammobile");
        /// <summary>
        /// Gmobile
        /// </summary>
        public static readonly ETelcoSMSOTP GTEL = new ETelcoSMSOTP(7, "GTEL", "Gmobile");
        /// <summary>
        /// Wintel
        /// </summary>
        public static readonly ETelcoSMSOTP WIN = new ETelcoSMSOTP(8, "REDDI", "Wintel");
        /// <summary>
        /// Khác
        /// </summary>
        public static readonly ETelcoSMSOTP Other = new ETelcoSMSOTP(0, "OTHER", "Khác");
        /* Thêm enum tại đây */
        public ETelcoSMSOTP(int id, string name, string description) : base(id, name, description)
        {
        }
    }

    public class ETelcoMNP : Enumeration<ETelcoMNP, int>
    {
        /// <summary>
        /// Vinaphone
        /// </summary>
        public static readonly ETelcoMNP GPC = new ETelcoMNP(1, "GPC", "Vinaphone");
        /// <summary>
        /// Mobiphone
        /// </summary>
        public static readonly ETelcoMNP VMS = new ETelcoMNP(2, "VMS", "Mobiphone");
        /// <summary>
        /// Viettel
        /// </summary>
        public static readonly ETelcoMNP VTEL = new ETelcoMNP(3, "VTEL", "Viettel");
        /// <summary>
        /// Vietnammobile
        /// </summary>
        public static readonly ETelcoMNP VNM = new ETelcoMNP(6, "VNM", "Vietnammobile");
        /// <summary>
        /// Gmobile
        /// </summary>
        public static readonly ETelcoMNP GTEL = new ETelcoMNP(7, "GTEL", "Gmobile");
        /// <summary>
        /// Wintel
        /// </summary>
        public static readonly ETelcoMNP WIN = new ETelcoMNP(8, "WINTEL", "Wintel");
        /* Thêm enum tại đây */
        public ETelcoMNP(int id, string name, string description) : base(id, name, description)
        {
        }
    }
}
