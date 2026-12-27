using GymPro.Business.Dtos;
using GymPro.Domain.Abstractions;
using GymPro.Domain.Exceptions;
using GymPro.Domain.Models;

namespace GymPro.Business.Services;

public sealed class MembershipService
{
    private readonly IMembershipRepository _memberships;
    private readonly IMemberRepository _members;
    private readonly IPackageRepository _packages;
    private readonly AccessControl _access;

    public MembershipService(IMembershipRepository memberships, IMemberRepository members, IPackageRepository packages, AccessControl access)
    {
        _memberships = memberships;
        _members = members;
        _packages = packages;
        _access = access;
    }

    public List<MembershipDetail> GetByMember(int memberId) => _memberships.GetByMember(memberId);

    public MembershipDetail? GetLatest(int memberId) => _memberships.GetLatestForMember(memberId);

    public List<MemberOverview> GetExpiringSoon(int days) => _memberships.GetExpiringSoon(days);

    /// <summary>
    /// Tính trước ngày bắt đầu / kết thúc, số tiền và kiểm tra trùng lấn thời gian.
    /// Nếu ContinueFromCurrent = true, gói mới sẽ nối tiếp sau ngày kết thúc của gói hiện có.
    /// </summary>
    public MembershipPreview BuildPreview(int memberId, int packageId, DateTime startDate, bool continueFromCurrent)
    {
        var member = _members.GetById(memberId)
            ?? throw new BusinessException("Hội viên không tồn tại.");
        var package = _packages.GetById(packageId)
            ?? throw new BusinessException("Gói tập không tồn tại.");

        if (startDate == default) startDate = DateTime.Today;

        var preview = new MembershipPreview
        {
            MemberId = memberId,
            PackageId = packageId,
            PackageName = package.PackageName,
            Price = package.Price,
            StartDate = startDate.Date,
            EndDate = startDate.Date.AddDays(package.DurationDays - 1),
            TotalDays = package.DurationDays
        };

        if (member.Status != "Active")
        {
            preview.ConflictMessage = "Hội viên đang bị khóa hoặc đã nghỉ, không thể đăng ký gói tập.";
            return preview;
        }
        if (!package.IsActive)
        {
            preview.ConflictMessage = "Gói tập này đã ngừng kinh doanh, vui lòng chọn gói khác.";
            return preview;
        }

        var existing = _memberships.GetByMember(memberId)
            .Where(m => m.StoredStatus == "Active")
            .ToList();

        DateTime? latestEnd = existing.Count == 0 ? null : existing.Max(m => m.EndDate);
        var effectiveStart = startDate.Date;
        var isExtended = false;

        if (continueFromCurrent && latestEnd.HasValue && latestEnd.Value >= effectiveStart)
        {
            effectiveStart = latestEnd.Value.AddDays(1);
            isExtended = true;
        }

        var endDate = effectiveStart.AddDays(package.DurationDays - 1);
        preview.StartDate = effectiveStart;
        preview.EndDate = endDate;
        preview.IsExtended = isExtended;
        preview.PreviousEndDate = isExtended ? latestEnd : null;

        var conflict = existing.FirstOrDefault(m => m.StartDate <= endDate && effectiveStart <= m.EndDate);
        if (conflict is not null)
        {
            preview.ConflictMessage =
                $"Khoảng thời gian bị trùng với gói {conflict.PackageName} ({conflict.StartDate:dd/MM/yyyy} - {conflict.EndDate:dd/MM/yyyy}). " +
                "Hãy bật \"Gia hạn nối tiếp gói hiện tại\" hoặc chọn ngày bắt đầu khác.";
        }

        return preview;
    }

    public MembershipDetail Register(int memberId, int packageId, DateTime startDate, bool continueFromCurrent, decimal? amountPaid, string? paymentMethod, string? notes, int? createdBy)
    {
        _access.Demand(createdBy, Permissions.ManageMembership);
        var preview = BuildPreview(memberId, packageId, startDate, continueFromCurrent);
        if (!preview.IsValid)
            throw new BusinessException(preview.ConflictMessage!, "StartDate");
        if (amountPaid.HasValue && amountPaid.Value < 0)
            throw new BusinessException("Số tiền thanh toán không được âm.", "AmountPaid");

        return _memberships.Register(memberId, packageId, preview.StartDate, amountPaid ?? preview.Price, paymentMethod, notes, createdBy)
            ?? throw new BusinessException("Không thể đăng ký gói tập. Vui lòng thử lại.");
    }

    /// <summary>
    /// Xem trước nâng cấp: gói mới bắt đầu từ hôm nay, gói cũ bị hủy; phí nâng cấp mặc định = giá mới - giá cũ.
    /// </summary>
    public UpgradePreview GetUpgradePreview(int membershipId, int newPackageId)
    {
        var old = _memberships.GetById(membershipId);
        if (old is null)
        {
            return new UpgradePreview { MembershipId = membershipId, NewPackageId = newPackageId, ConflictMessage = "Không tìm thấy gói tập cần nâng cấp." };
        }

        var newPackage = _packages.GetById(newPackageId);
        var preview = new UpgradePreview
        {
            MembershipId = membershipId,
            MemberId = old.MemberId,
            OldPackageName = old.PackageName,
            OldPrice = old.PackageListPrice,
            OldEndDate = old.EndDate,
            NewPackageId = newPackageId,
            NewPackageName = newPackage?.PackageName ?? string.Empty,
            NewDurationDays = newPackage?.DurationDays ?? 0,
            NewPrice = newPackage?.Price ?? 0,
            NewStartDate = DateTime.Today,
            NewEndDate = DateTime.Today.AddDays((newPackage?.DurationDays ?? 1) - 1)
        };

        if (newPackage is null)
        {
            preview.ConflictMessage = "Gói tập nâng cấp không tồn tại.";
            return preview;
        }
        if (!newPackage.IsActive)
        {
            preview.ConflictMessage = "Gói tập nâng cấp đã ngừng kinh doanh.";
            return preview;
        }
        if (old.StoredStatus != "Active" || old.EffectiveStatus != "Active")
        {
            preview.ConflictMessage = "Chỉ có thể nâng cấp gói tập đang trong thời gian hiệu lực.";
            return preview;
        }
        var member = _members.GetById(old.MemberId);
        if (member is null || member.Status != "Active")
        {
            preview.ConflictMessage = "Không thể nâng cấp gói cho hội viên đang bị khóa hoặc đã nghỉ.";
            return preview;
        }
        if (newPackage.PackageId == old.PackageId ||
            (newPackage.Price <= old.PackageListPrice && newPackage.DurationDays <= old.DurationDays))
        {
            preview.ConflictMessage = "Gói mới phải cao hơn gói hiện tại về giá bán hoặc thời hạn.";
            return preview;
        }

        var others = _memberships.GetByMember(old.MemberId)
            .Where(m => m.MembershipId != membershipId && m.StoredStatus == "Active" && m.EndDate >= DateTime.Today)
            .ToList();
        if (others.Count > 0)
        {
            preview.ConflictMessage = "Hội viên đang có gói tập khác xếp lịch tiếp theo. Vui lòng xử lý gói đó trước khi nâng cấp.";
            return preview;
        }

        preview.DefaultFee = Math.Max(0, newPackage.Price - old.PackageListPrice);
        return preview;
    }

    public MembershipDetail Upgrade(int membershipId, int newPackageId, decimal? amountPaid, string? paymentMethod, string? notes, int? createdBy)
    {
        _access.Demand(createdBy, Permissions.ManageMembership);
        var preview = GetUpgradePreview(membershipId, newPackageId);
        if (!preview.IsValid)
            throw new BusinessException(preview.ConflictMessage!);
        if (amountPaid.HasValue && amountPaid.Value < 0)
            throw new BusinessException("Phí nâng cấp không được âm.", "AmountPaid");

        return _memberships.Upgrade(membershipId, newPackageId, amountPaid ?? preview.DefaultFee, paymentMethod, notes, createdBy)
            ?? throw new BusinessException("Không thể nâng cấp gói tập. Vui lòng thử lại.");
    }

    public void Cancel(int membershipId, int? actorId)
    {
        _access.Demand(actorId, Permissions.CancelMembership);
        _memberships.Cancel(membershipId);
    }
}
