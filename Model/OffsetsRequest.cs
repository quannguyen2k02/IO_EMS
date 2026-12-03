namespace IOMotion.Model
{
    public class OffsetsRequest
    {
        public int IOId { get; set; }
        public string? ModelName { get; set; }
        public ICollection<OffsetDTO>? Offsets { get; set; }
    }
}
