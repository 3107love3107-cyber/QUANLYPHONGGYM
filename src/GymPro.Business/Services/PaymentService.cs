using GymPro.Domain.Abstractions;
using GymPro.Domain.Exceptions;
using GymPro.Domain.Models;

namespace GymPro.Business.Services;

public sealed class PaymentService
{
    private readonly IPaymentRepository _payments;
    private readonly AccessControl _access;

    public PaymentService(IPaymentRepository payments, AccessControl access)
    {
        _payments = payments;
        _access = access;
    }

    public List<PaymentDetail> GetByMember(int memberId) => _payments.GetByMember(memberId);

    public List<PaymentDetail> GetRecent(int top = 50) => _payments.GetRecent(top);

    public PaymentDetail? GetById(int paymentId) => _payments.GetById(paymentId);

    /// <summary>
    /// Hoàn toàn bộ một giao dịch đã thu (chỉ Admin — quyền <c>payments.refund</c>).
    /// Giao dịch chuyển sang trạng thái Refunded và không còn được tính vào doanh thu báo cáo.
    /// Gói tập / hợp đồng PT liên quan không tự động hủy (người dùng chủ động hủy nếu cần).
    /// </summary>
    public void Refund(int paymentId, string? reason, int? actorId)
    {
        _access.Demand(actorId, Permissions.RefundPayment);
        if (paymentId <= 0)
            throw new BusinessException("Vui lòng chọn giao dịch cần hoàn tiền.");

        var payment = _payments.GetById(paymentId)
            ?? throw new BusinessException("Giao dịch thanh toán không tồn tại.");
        if (payment.IsRefunded)
            throw new BusinessException($"Giao dịch {payment.PaymentCode} đã được hoàn tiền trước đó.");

        reason = string.IsNullOrWhiteSpace(reason) ? null : reason!.Trim();
        if (reason is { Length: > 300 })
            throw new BusinessException("Lý do hoàn tiền tối đa 300 ký tự.", "Reason");

        _payments.Refund(paymentId, reason, actorId);
    }
}
