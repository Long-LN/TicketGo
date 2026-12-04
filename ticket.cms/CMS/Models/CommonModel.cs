using DataAccess.AdminAPI.DTO;
using Lib.Utils.Models;

namespace CMS.Models
{
    public class NestedOrder
    {
        public int Id { get; set; }
        public int FatherID { get; set; }
        public int Order { get; set; }
    }

    public class ModelFunctionDetail
    {
        public List<Functions> ListFunction { get; set; }
        public Functions FunctionDetail { get; set; }
    }

    public class state
    {
        public bool @checked { set; get; }
        public bool disabled { set; get; }
        public bool expanded { set; get; }
        public bool selected { set; get; }

    }

    public class TreeFunction
    {
        public int FuntionId { set; get; }
        public int ParentId { get; set; }
        public List<TreeFunction> nodes { get; set; }
        public string text { get; set; }
        public int status { get; set; }
        public bool selectable { get; set; }
        public state state { get; set; }
        public string icon { get; set; }
        public bool IsBtnGrant { get; set; }
    }

    public class TreeDataFunction
    {
        public int FunctionID { get; set; }
        public string FunctionName { get; set; }
        public int ParentID { get; set; }
        public List<TreeDataFunction> Childrent { get; set; }
        public string CssIcon { get; set; }
        public bool IsReport { get; set; }
        public bool IsView { get; set; }
        public bool IsGrant { get; set; }
        public bool IsInsert { get; set; }
        public bool IsUpdate { get; set; }
        public bool IsDelete { get; set; }
    }

    public class FunctionsGrant
    {
        public int FunctionID { get; set; }
        public int ParentID { get; set; }
        public string FunctionName { get; set; }
        public string FatherName { get; set; }
        public bool IsReport { get; set; }
        public string CssIcon { get; set; }
        public bool IsGrant { get; set; }
        public bool IsInsert { get; set; }
        public bool IsUpdate { get; set; }
        public bool IsDelete { get; set; }
    }

    public class AddGrantFunction
    {
        public int FunctionId { get; set; }
        public bool IsGrant { get; set; }
        public bool IsInsert { get; set; }
        public bool IsUpdate { get; set; }
        public bool IsDelete { get; set; }
    }

    public class DeleteGrantFunction
    {
        public int FunctionId { get; set; }
    }

    public class CategoryTree : TreeModel
    {
        public int CategoryID { get; set; }
        public int ParentID { get; set; }
        public List<CategoryTree> nodes { get; set; }
    }
    public class TreeModel
    {
        public string text { get; set; }
        public int status { get; set; }
        public bool selectable { get; set; }
        public state state { get; set; }
        public string icon { get; set; }
    }

    public class DateRangePickerModel
    {
        public string ContainerId { get; set; } = "dateRangePickerContainer";
        public string InputId { get; set; } = "filterDateRange";
        public string FromDateId { get; set; } = "filterFromDate";
        public string ToDateId { get; set; } = "filterToDate";
        public string Label { get; set; } = "TỪ NGÀY - ĐẾN NGÀY";
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }
}
