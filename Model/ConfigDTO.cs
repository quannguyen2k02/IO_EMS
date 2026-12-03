namespace IOMotion.Model;

public class ConfigDTO
{
    public string? Station { get; set; }
    public string? Cylinder { get; set; }
    public string? Port { get; set; }
    public int? Retest { get; set; }
    public int? PortNo { get; set; }
    public string? Template { get; set; }

    public int? LightSource1 { get; set; }
    public int? LightSource2 { get; set; }
    public int? Priority { get; set; }
    public string? TestPosition { get; set; }
    public ConfigDTO() 
    {
        Station = "";
        Cylinder = "";
        Port = "";
        Retest = 0;
        PortNo = 0;
        LightSource1 = 0;
        LightSource2 = 0;
        Priority = 0;
        TestPosition = "";
        Template = "";
    }
}
