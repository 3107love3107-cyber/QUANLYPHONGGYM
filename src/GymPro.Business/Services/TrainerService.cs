using GymPro.Domain.Abstractions;
using GymPro.Domain.Exceptions;
using GymPro.Domain.Models;

namespace GymPro.Business.Services;

public sealed class TrainerService
{
    private static readonly string[] ValidGenders = { "Nam", "Nữ", "Khác" };
    private static readonly string[] ValidStatuses = { "Active", "OnLeave", "Inactive" };

    private readonly ITrainerRepository _trainers;
    private readonly AccessControl _access;

    public TrainerService(ITrainerRepository trainers, AccessControl access)
    {
        _trainers = trainers;
        _access = access;
    }

    public List<TrainerWorkload> Search(string? keyword, string? status) => _trainers.Search(keyword, status);

    public List<Trainer> GetActive() => _trainers.GetActive();

    public Trainer? GetById(int trainerId) => _trainers.GetById(trainerId);

    public int Save(Trainer trainer, int? actorId)
    {
        _access.Demand(actorId, Permissions.ManageTrainers);
        if (trainer is null) throw new BusinessException("Dữ liệu huấn luyện viên không hợp lệ.");

        trainer.FullName = (trainer.FullName ?? string.Empty).Trim();
        trainer.Gender = (trainer.Gender ?? string.Empty).Trim();
        trainer.Phone = Validation.NormalizePhone(trainer.Phone);
        trainer.Email = Validation.ValidateEmail(trainer.Email);
        trainer.Specialization = (trainer.Specialization ?? string.Empty).Trim();
        trainer.Bio = string.IsNullOrWhiteSpace(trainer.Bio) ? null : trainer.Bio!.Trim();

        if (trainer.FullName.Length < 2 || trainer.FullName.Length > 100)
            throw new BusinessException("Họ tên huấn luyện viên phải từ 2 đến 100 ký tự.", "FullName");
        if (!ValidGenders.Contains(trainer.Gender))
            throw new BusinessException("Giới tính không hợp lệ.", "Gender");
        if (trainer.Specialization.Length < 2 || trainer.Specialization.Length > 100)
            throw new BusinessException("Chuyên môn phải từ 2 đến 100 ký tự.", "Specialization");
        if (trainer.HireDate == default) trainer.HireDate = DateTime.Today;
        if (trainer.HireDate.Date > DateTime.Today)
            throw new BusinessException("Ngày vào làm không được ở tương lai.", "HireDate");
        if (!ValidStatuses.Contains(trainer.Status))
            throw new BusinessException("Trạng thái huấn luyện viên không hợp lệ.", "Status");
        if (trainer.Bio is { Length: > 400 })
            throw new BusinessException("Giới thiệu tối đa 400 ký tự.", "Bio");

        if (_trainers.PhoneExists(trainer.Phone, trainer.TrainerId == 0 ? null : trainer.TrainerId))
            throw new BusinessException("Số điện thoại này đã được sử dụng bởi huấn luyện viên khác.", "Phone");

        if (trainer.TrainerId == 0) return _trainers.Insert(trainer);

        if (_trainers.GetById(trainer.TrainerId) is null)
            throw new BusinessException("Không tìm thấy huấn luyện viên cần cập nhật.");
        _trainers.Update(trainer);
        return trainer.TrainerId;
    }

    public void SetStatus(int trainerId, string status, int? actorId)
    {
        _access.Demand(actorId, Permissions.ManageTrainers);
        if (!ValidStatuses.Contains(status))
            throw new BusinessException("Trạng thái huấn luyện viên không hợp lệ.");
        if (_trainers.GetById(trainerId) is null)
            throw new BusinessException("Không tìm thấy huấn luyện viên.");
        _trainers.UpdateStatus(trainerId, status);
    }
}
