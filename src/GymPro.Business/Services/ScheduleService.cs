using GymPro.Domain.Abstractions;
using GymPro.Domain.Exceptions;
using GymPro.Domain.Models;

namespace GymPro.Business.Services;

public sealed class ScheduleService
{
    private readonly IScheduleRepository _schedules;
    private readonly IPtRepository _pt;
    private readonly AccessControl _access;

    public ScheduleService(IScheduleRepository schedules, IPtRepository pt, AccessControl access)
    {
        _schedules = schedules;
        _pt = pt;
        _access = access;
    }

    public List<PtScheduleDetail> Search(string? keyword, string? status) => _schedules.Search(keyword, status);

    public PtScheduleDetail? GetById(int scheduleId) => _schedules.GetById(scheduleId);

    public int CreateSchedule(int contractId, DateTime scheduleDate, TimeSpan startTime, int durationMinutes, string? room, string? notes, int? createdBy)
    {
        _access.Demand(createdBy, Permissions.ManageSchedules);
        var contract = _pt.GetContract(contractId)
            ?? throw new BusinessException("Hợp đồng PT không tồn tại.", "ContractId");
        if (contract.EffectiveStatus != "Active")
            throw new BusinessException($"Hợp đồng {contract.ContractCode} không còn hiệu lực ({contract.EffectiveStatusText}).", "ContractId");
        if (contract.AvailableSessions <= 0)
            throw new BusinessException($"Hợp đồng {contract.ContractCode} không còn buổi trống để xếp lịch (đã tập {contract.UsedSessions}/{contract.TotalSessions}, đã xếp lịch {contract.ScheduledSessions} buổi).", "ContractId");

        scheduleDate = scheduleDate.Date;
        if (scheduleDate < DateTime.Today)
            throw new BusinessException("Ngày tập không được ở quá khứ.", "ScheduleDate");
        if (scheduleDate < contract.StartDate || scheduleDate > contract.EndDate)
            throw new BusinessException($"Ngày tập phải nằm trong thời hạn hợp đồng ({contract.StartDate:dd/MM/yyyy} - {contract.EndDate:dd/MM/yyyy}).", "ScheduleDate");
        if (durationMinutes is < 15 or > 300)
            throw new BusinessException("Thời lượng buổi tập phải từ 15 đến 300 phút.", "DurationMinutes");
        if (room is { Length: > 50 })
            throw new BusinessException("Tên phòng tối đa 50 ký tự.", "Room");
        if (notes is { Length: > 300 })
            throw new BusinessException("Ghi chú tối đa 300 ký tự.", "Notes");
        if (startTime < TimeSpan.Zero || startTime + TimeSpan.FromMinutes(durationMinutes) >= TimeSpan.FromDays(1))
            throw new BusinessException("Khung giờ tập vượt quá ngày đã chọn. Vui lòng chọn giờ bắt đầu sớm hơn hoặc giảm thời lượng.", "ScheduleDate");

        var roomName = string.IsNullOrWhiteSpace(room) ? null : room!.Trim();
        if (roomName is not null && _schedules.HasRoomConflict(scheduleDate, startTime, durationMinutes, roomName))
            throw new BusinessException($"Phòng tập \"{roomName}\" đã có lịch khác trùng khung giờ này. Vui lòng chọn phòng hoặc khung giờ khác.", "Room");

        return _schedules.CreateSchedule(contractId, scheduleDate, startTime, durationMinutes, roomName, notes, createdBy);
    }

    public void CompleteSchedule(int scheduleId, string? notes, int? createdBy)
    {
        _access.Demand(createdBy, Permissions.ManageSchedules);
        var schedule = _schedules.GetById(scheduleId)
            ?? throw new BusinessException("Lịch tập không tồn tại.");
        if (schedule.Status != "Scheduled")
            throw new BusinessException($"Lịch {schedule.ScheduleCode} không ở trạng thái chờ hoàn thành ({schedule.StatusText}).");
        _schedules.CompleteSchedule(scheduleId, notes, createdBy);
    }

    public void CancelSchedule(int scheduleId, int? actorId)
    {
        _access.Demand(actorId, Permissions.ManageSchedules);
        var schedule = _schedules.GetById(scheduleId)
            ?? throw new BusinessException("Lịch tập không tồn tại.");
        if (schedule.Status != "Scheduled")
            throw new BusinessException($"Chỉ có thể hủy lịch đang chờ hoàn thành (lịch {schedule.ScheduleCode} hiện {schedule.StatusText.ToLowerInvariant()}).");
        _schedules.CancelSchedule(scheduleId);
    }
}
