namespace IOMotion.Model
{
    public class VccdDTO
    {
        public int IOId { get; set; }
        public string Module { get; set; } = string.Empty;
        public string Camera { get; set; } = string.Empty;
        public int ExposureTime { get; set; }
    }
}
