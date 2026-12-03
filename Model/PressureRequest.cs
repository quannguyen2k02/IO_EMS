namespace IOMotion.Model
{
    public class PressureRequest
    {
        public int IOId { get; set; }
        public string ModelName { get; set; }
        public ICollection<PressureDTO>? PressureItems { get; set; }
        public DateTime CreateDate { get; set; }
    }
}
