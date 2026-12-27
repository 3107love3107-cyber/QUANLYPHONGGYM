using GymPro.Domain.Abstractions;
using GymPro.Domain.Exceptions;
using GymPro.Domain.Models;

namespace GymPro.Business.Services;

public sealed class PtService
{
    private readonly IPtRepository _pt;
    private readonly IMemberRepository _members;
    private readonly ITrainerRepository _trainers;
    private readonly AccessControl _access;

    public PtService(IPtRepository pt, IMemberRepository members, ITrainerRepository trainers, AccessControl access)
    {
        _pt = pt;
        _members = members;
        _trainers = trainers;
        _access = access;
    }

    public List<PtContractDetail> GetContracts(string? keyword, string? status) => _pt.GetContracts(keyword, status);

    public List<PtContractDetail> GetActiveContracts() => _pt.GetActiveContracts();

    public PtContractDetail? GetContract(int contractId) => _pt.GetContract(contractId);

    public List<PtSessionDetail> GetSessions(int? contractId = null, int top = 100) => _pt.GetSessions(contractId, top);

    public int CreateContract(int memberId, int trainerId, DateTime startDate, DateTime endDate, int totalSessions, decimal price, string? paymentMethod, string? notes, int? createdBy)
    {
        _access.Demand(createdBy, Permissions.ManagePtContracts);
        var member = _members.GetById(memberId) ?? throw new BusinessException("Hội viên không tồn tại.", "MemberId");
        if (member.Status != "Active")
            throw new BusinessException("Không thể tạo hợp đồng PT cho hội viên đang bị khóa hoặc đã nghỉ.", "MemberId");

        var trainer = _trainers.GetById(trainerId) ?? throw new BusinessException("Huấn luyện viên không tồn tại.", "TrainerId");
        if (trainer.Status != "Active")
            throw new BusinessException("Huấn luyện viên đang tạm nghỉ hoặc đã nghỉ, không thể nhận hợp đồng mới.", "TrainerId");

        startDate = startDate.Date;
        endDate = endDate.Date;
        if (endDate < startDate)
            throw new BusinessException("Ngày kết thúc phải sau hoặc bằng ngày bắt đầu.", "EndDate");
        if (endDate < DateTime.Today)
            throw new BusinessException("Ngày kết thúc hợp đồng phải từ hôm nay trở đi.", "EndDate");
        if (totalSessions < 1 || totalSessions > 200)
            throw new BusinessException("Số buổi tập phải từ 1 đến 200.", "TotalSessions");
        if (price < 0 || price > 1_000_000_000m)
            throw new BusinessException("Giá trị hợp đồng phải từ 0 đến 1.000.000.000 đ.", "Price");

        return _pt.CreateContract(memberId, trainerId, startDate, endDate, totalSessions, price, paymentMethod, notes, createdBy);
    }

    public void CompleteSession(int contractId, DateTime sessionDate, int durationMinutes, string? notes, int? createdBy)
    {
        _access.Demand(createdBy, Permissions.ManagePtContracts);
        var contract = _pt.GetContract(contractId)
            ?? throw new BusinessException("Hợp đồng PT không tồn tại.");

        if (contract.EffectiveStatus != "Active")
            throw new BusinessException($"Hợp đồng {contract.ContractCode} không còn hiệu lực ({contract.EffectiveStatusText}).");
        if (contract.RemainingSessions <= 0)
            throw new BusinessException($"Hợp đồng {contract.ContractCode} đã sử dụng hết {contract.TotalSessions} buổi.");
        if (contract.AvailableSessions <= 0)
            throw new BusinessException($"Các buổi còn lại của hợp đồng {contract.ContractCode} đã được xếp lịch. Vui lòng hoàn thành từ trang Lịch tập PT.");
        if (sessionDate > DateTime.Now.AddMinutes(1))
            throw new BusinessException("Thời gian buổi tập không được ở tương lai.", "SessionDate");
        if (sessionDate.Date < contract.StartDate || sessionDate.Date > contract.EndDate)
            throw new BusinessException(
                $"Thời gian buổi tập phải nằm trong thời hạn hợp đồng ({contract.StartDate:dd/MM/yyyy} - {contract.EndDate:dd/MM/yyyy}).",
                "SessionDate");
        if (durationMinutes < 15 || durationMinutes > 300)
            throw new BusinessException("Thời lượng buổi tập phải từ 15 đến 300 phút.", "DurationMinutes");

        _pt.CompleteSession(contractId, sessionDate, durationMinutes, notes, createdBy);
    }

    public void CancelContract(int contractId, int? actorId)
    {
        _access.Demand(actorId, Permissions.CancelPtContract);
        var contract = _pt.GetContract(contractId)
            ?? throw new BusinessException("Hợp đồng PT không tồn tại.");
        if (contract.StoredStatus != "Active")
            throw new BusinessException("Chỉ có thể hủy hợp đồng PT đang hiệu lực.");
        _pt.CancelContract(contractId);
    }
}
