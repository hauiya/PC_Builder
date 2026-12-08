namespace PCManagement.Domain.Entities.Recommendation;

/// <summary>Phần mềm cụ thể khách dùng (Photoshop, AutoCAD, Premiere, Blender…) và yêu cầu tối thiểu.</summary>
public class PhanMem
{
    public string MaPM { get; set; } = "";
    public string TenPM { get; set; } = "";
    public bool CanVGARoi { get; set; }
    public int RAMToiThieuGB { get; set; }
    public int DiemCPUToiThieu { get; set; }
    public int DiemVGAToiThieu { get; set; }
    public int VRAMToiThieuGB { get; set; }
}
