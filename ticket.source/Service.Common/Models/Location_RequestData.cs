namespace Service.Common.Models;

public class LocationCountry_ResponseData
{
    public int CountryID { get; set; }
    public string CountryCode { get; set; } = string.Empty;
    public string CountryName { get; set; } = string.Empty;
}
public class LocationGetProvince_RequestData
{
    public int CountryID { get; set; }
}
public class LocationProvince_ResponseData
{
    public int ProvinceID { get; set; }
    public string ProvinceCode { get; set; } = string.Empty;
    public string ProvinceName { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
}
public class LocationGetWard_RequestData
{
    public int ProvinceID { get; set; }
}
public class LocationWard_ResponseData
{
    public int WardID { get; set; }
    public string WardCode { get; set; } = string.Empty;
    public string WardName { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
}