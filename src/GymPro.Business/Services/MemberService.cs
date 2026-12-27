using GymPro.Domain.Abstractions;
using GymPro.Domain.Exceptions;
using GymPro.Domain.Models;

namespace GymPro.Business.Services;

public sealed class MemberService
{
    private static readonly string[] ValidGenders = { "Nam", "Nữ", "Khác" };
    private static readonly string[] ValidStatuses = { "Active", "Locked", "Inactive" };

    private readonly IMemberRepository _members;
    private readonly IMembershipRepository _memberships;
    private readonly AccessControl _access;

    public MemberService(IMemberRepository members, IMembershipRepository memberships, AccessControl access)
    {
        _members = members;
        _memberships = memberships;
        _access = access;
    }

    public List<MemberOverview> Search(string? keyword, string? status) => _members.Search(keyword, status);

    public MemberOverview? GetOverview(int memberId) => _members.GetOverview(memberId);

    public Member? GetById(int memberId) => _members.GetById(memberId);

    public List<MembershipDetail> GetMemberships(int memberId) => _memberships.GetByMember(memberId);

    public int Save(Member member, int? actorId)
    {
        _access.Demand(actorId, Permissions.ManageMembers);
        if (member is null) throw new BusinessException("Dữ liệu hội viên không hợp lệ.");

        member.FullName = (member.FullName ?? string.Empty).Trim();
        member.Gender = (member.Gender ?? string.Empty).Trim();
        member.Email = Validation.ValidateEmail(member.Email);
        member.Phone = Validation.NormalizePhone(member.Phone);
        member.Address = string.IsNullOrWhiteSpace(member.Address) ? null : member.Address!.Trim();
        member.EmergencyContact = string.IsNullOrWhiteSpace(member.EmergencyContact) ? null : member.EmergencyContact!.Trim();
        member.Notes = string.IsNullOrWhiteSpace(member.Notes) ? null : member.Notes!.Trim();

        if (member.FullName.Length < 2 || member.FullName.Length > 100)
            throw new BusinessException("Họ tên phải từ 2 đến 100 ký tự.", "FullName");
        if (!ValidGenders.Contains(member.Gender))
            throw new BusinessException("Giới tính không hợp lệ.", "Gender");

        var today = DateTime.Today;
        if (member.DateOfBirth == default)
            throw new BusinessException("Vui lòng chọn ngày sinh.", "DateOfBirth");
        var age = Validation.Age(member.DateOfBirth, today);
        if (age < 12)
            throw new BusinessException("Hội viên phải từ 12 tuổi trở lên.", "DateOfBirth");
        if (age > 100)
            throw new BusinessException("Ngày sinh không hợp lệ (tuổi tối đa là 100).", "DateOfBirth");

        if (member.JoinDate == default) member.JoinDate = today;
        if (member.JoinDate.Date > today)
            throw new BusinessException("Ngày tham gia không được ở tương lai.", "JoinDate");

        if (!ValidStatuses.Contains(member.Status))
            throw new BusinessException("Trạng thái hội viên không hợp lệ.", "Status");

        if (_members.PhoneExists(member.Phone, member.MemberId == 0 ? null : member.MemberId))
            throw new BusinessException("Số điện thoại này đã được sử dụng bởi hội viên khác.", "Phone");

        if (member.MemberId == 0)
            return _members.Insert(member);

        var existing = _members.GetById(member.MemberId)
            ?? throw new BusinessException("Không tìm thấy hội viên cần cập nhật.");
        member.MemberCode = existing.MemberCode;
        _members.Update(member);
        return member.MemberId;
    }

    public void SetStatus(int memberId, string status, int? actorId)
    {
        _access.Demand(actorId, Permissions.ManageMembers);
        if (!ValidStatuses.Contains(status))
            throw new BusinessException("Trạng thái hội viên không hợp lệ.");
        if (_members.GetById(memberId) is null)
            throw new BusinessException("Không tìm thấy hội viên.");
        _members.UpdateStatus(memberId, status);
    }

    public void SetActive(int memberId, bool active, int? actorId) => SetStatus(memberId, active ? "Active" : "Locked", actorId);
}
