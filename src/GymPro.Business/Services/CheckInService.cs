using GymPro.Business.Dtos;
using GymPro.Domain.Abstractions;
using GymPro.Domain.Exceptions;
using GymPro.Domain.Models;

namespace GymPro.Business.Services;

public sealed class CheckInService
{
    private readonly ICheckInRepository _checkIns;
    private readonly IMemberRepository _members;
    private readonly AccessControl _access;

    public CheckInService(ICheckInRepository checkIns, IMemberRepository members, AccessControl access)
    {
        _checkIns = checkIns;
        _members = members;
        _access = access;
    }

    /// <summary>Tra cứu hội viên theo mã, số điện thoại hoặc họ tên (hỗ trợ không dấu).</summary>
    public MemberLookupResult LookupMember(string? keyword)
    {
        var kw = (keyword ?? string.Empty).Trim();
        if (kw.Length == 0)
            return new MemberLookupResult { Message = "Vui lòng nhập mã hội viên, số điện thoại hoặc họ tên." };

        var list = _members.Search(kw, null);
        if (list.Count == 0)
            return new MemberLookupResult { Message = $"Không tìm thấy hội viên phù hợp với \"{kw}\"." };

        var exact = list.FirstOrDefault(m =>
            string.Equals(m.MemberCode, kw, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(m.CardCode, kw, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(m.Phone, kw, StringComparison.OrdinalIgnoreCase));
        if (exact is not null) return new MemberLookupResult { Member = exact };

        if (list.Count == 1) return new MemberLookupResult { Member = list[0] };

        return new MemberLookupResult
        {
            Message = $"Tìm thấy {list.Count} hội viên phù hợp. Vui lòng nhập chính xác mã hội viên hoặc số điện thoại."
        };
    }

    public AttendanceDetail CheckIn(int memberId, string? note, int? createdBy)
    {
        _access.Demand(createdBy, Permissions.UseCheckIn);
        if (memberId <= 0) throw new BusinessException("Vui lòng chọn hội viên cần điểm danh.");
        return _checkIns.CheckIn(memberId, note, createdBy);
    }

    public AttendanceDetail CheckOut(int checkInId, int? actorId)
    {
        _access.Demand(actorId, Permissions.UseCheckIn);
        return _checkIns.CheckOut(checkInId);
    }

    public List<AttendanceDetail> GetToday() => _checkIns.GetToday();

    public List<AttendanceDetail> GetOpen() => _checkIns.GetOpen();

    public List<AttendanceDetail> GetByMember(int memberId, int top = 20) => _checkIns.GetByMember(memberId, top);

    public bool IsInGym(int memberId) => _checkIns.GetOpen().Any(c => c.MemberId == memberId);
}
