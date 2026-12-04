namespace DataAccess.Ticket.DTO;

public class LocationCountryDto
{
    public int CountryID { get; set; }
    public string CountryCode { get; set; } = string.Empty;
    public string CountryName { get; set; } = string.Empty;
}
public class LocationGetProvinceRequest
{
    public int CountryID { get; set; }
}
public class LocationProvinceDto
{
    public int ProvinceID { get; set; }
    public string ProvinceCode { get; set; } = string.Empty;
    public string ProvinceName { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
}
public class LocationGetWardRequest
{
    public int ProvinceID { get; set; }
}
public class LocationWardDto
{
    public int WardID { get; set; }
    public string WardCode { get; set;} = string.Empty;
    public string WardName { get; set;} = string.Empty;
    public string Type { get; set; } = string.Empty;
}