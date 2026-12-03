namespace IOMotion.Model
{
    public class VccdRequest
    {
        public int IOId { get; set; }
        public List<VccdDTO> Vccds { get; set; } = new();
    }
}
