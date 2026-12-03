namespace IOMotion.Model
{
    public class ReplacementRecordDTO
    {
        public string? IOName { get; set; }       // 线体
        public int? IOId { get; set; }            // lấy từ App.config, không có trong CSV
        public string? Port { get; set; }         // 项目
        public string? MaxSpec { get; set; }      // Spec标准
        public string? Spec { get; set; }         // 实际值
        public DateTime ReplaceDate { get; set; } // 更换Date
        public string? EmployeeName { get; set; } // 人员姓名
        public string? EmployeeCode { get; set; } // 人员ID
    }
}
