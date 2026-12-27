using GymPro.Domain.Abstractions;
using GymPro.Domain.Exceptions;
using GymPro.Domain.Models;

namespace GymPro.Business.Services;

public sealed class PackageService
{
    private readonly IPackageRepository _packages;
    private readonly AccessControl _access;

    public PackageService(IPackageRepository packages, AccessControl access)
    {
        _packages = packages;
        _access = access;
    }

    public List<PackagePerformance> Search(string? keyword, bool? isActive) => _packages.GetAll(keyword, isActive);

    public List<MembershipPackage> GetActive() => _packages.GetActive();

    public MembershipPackage? GetById(int packageId) => _packages.GetById(packageId);

    public int Save(MembershipPackage package, int? actorId)
    {
        _access.Demand(actorId, Permissions.ManagePackages);
        if (package is null) throw new BusinessException("Dữ liệu gói tập không hợp lệ.");

        package.PackageCode = Validation.ValidatePackageCode(package.PackageCode);
        package.PackageName = (package.PackageName ?? string.Empty).Trim();
        package.Description = string.IsNullOrWhiteSpace(package.Description) ? null : package.Description!.Trim();

        if (package.PackageName.Length < 2 || package.PackageName.Length > 100)
            throw new BusinessException("Tên gói phải từ 2 đến 100 ký tự.", "PackageName");
        if (package.DurationDays < 1 || package.DurationDays > 3650)
            throw new BusinessException("Thời hạn gói phải từ 1 đến 3650 ngày.", "DurationDays");
        if (package.Price < 0 || package.Price > 1_000_000_000m)
            throw new BusinessException("Giá gói phải từ 0 đến 1.000.000.000 đ.", "Price");
        if (package.Description is { Length: > 300 })
            throw new BusinessException("Mô tả tối đa 300 ký tự.", "Description");

        if (_packages.CodeExists(package.PackageCode, package.PackageId == 0 ? null : package.PackageId))
            throw new BusinessException("Mã gói tập đã tồn tại. Vui lòng chọn mã khác.", "PackageCode");

        if (package.PackageId == 0) return _packages.Insert(package);

        if (_packages.GetById(package.PackageId) is null)
            throw new BusinessException("Không tìm thấy gói tập cần cập nhật.");
        _packages.Update(package);
        return package.PackageId;
    }

    public void SetActive(int packageId, bool isActive, int? actorId)
    {
        _access.Demand(actorId, Permissions.ManagePackages);
        if (_packages.GetById(packageId) is null)
            throw new BusinessException("Không tìm thấy gói tập.");
        _packages.SetActive(packageId, isActive);
    }
}
