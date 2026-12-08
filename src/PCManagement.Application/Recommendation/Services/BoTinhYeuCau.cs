using PCManagement.Application.Recommendation.Dtos;
using PCManagement.Domain.Entities.Recommendation;

namespace PCManagement.Application.Recommendation.Services;

/// <summary>Gộp yêu cầu của hồ sơ nhu cầu với các phần mềm khách chọn: mỗi tiêu chí lấy mức cao nhất.</summary>
public static class BoTinhYeuCau
{
    public static YeuCauCauHinh Gop(HoSoNhuCau hoSo, IEnumerable<PhanMem> phanMems)
    {
        var ds = phanMems.ToList();
        return new YeuCauCauHinh
        {
            RAMToiThieuGB = ds.Select(p => p.RAMToiThieuGB).Append(hoSo.RAMToiThieuGB).Max(),
            SSDToiThieuGB = hoSo.SSDToiThieuGB,
            DiemCPUToiThieu = ds.Select(p => p.DiemCPUToiThieu).Append(hoSo.DiemCPUToiThieu).Max(),
            DiemVGAToiThieu = ds.Select(p => p.DiemVGAToiThieu).Append(hoSo.DiemVGAToiThieu).Max(),
            VRAMToiThieuGB = ds.Select(p => p.VRAMToiThieuGB).DefaultIfEmpty(0).Max(),
            CanVGARoi = hoSo.CanVGARoi || ds.Any(p => p.CanVGARoi),
            TyLe = hoSo.PhanBoNganSachs.ToDictionary(p => p.MaNhom, p => p.TyLe),
            UuTien = hoSo.PhanBoNganSachs.ToDictionary(p => p.MaNhom, p => p.MucDoUuTien),
        };
    }
}
