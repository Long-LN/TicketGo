namespace Model.HomePage
{
    public class CancelScheduleRequestData
    {
        public int ScheduleId { get; set; }

        public string Reason { get; set; } = string.Empty;

        public string ModifiedBy { get; set; } = string.Empty;
    }
}
