namespace IOMotion.Model
{
    public class IOMotionRequest
    {
        public int IOId { get; set; }
        public string? ModelName { get; set; }
        public ICollection<IOMotionDTO>? MotionPoints { get; set; }
    }
}
