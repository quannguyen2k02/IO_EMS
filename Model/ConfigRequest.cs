namespace IOMotion.Model
{
    public class ConfigRequest
    {
        public int IOId { get; set; }
        public string ModelName { get; set; }
        public ICollection<ConfigDTO>? IOConfigs { get; set; }
        public DateTime CreateDate { get; set; } = DateTime.Now;
    }
}
