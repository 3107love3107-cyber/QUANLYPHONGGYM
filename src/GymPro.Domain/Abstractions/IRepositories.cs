using GymPro.Domain.Models;

namespace GymPro.Domain.Abstractions;

public interface IUserRepository
{
    User? GetById(int userId);
    UserAuthRecord? GetAuthByUsername(string username);
    UserAuthRecord? GetAuthById(int userId);
    LoginAttemptState RecordLoginFailure(int userId, int maxAttempts, int lockoutMinutes);
    void RecordLoginSuccess(int userId, string? upgradedPasswordHash);
    void ChangePassword(int userId, string newPasswordHash);
}

public interface IMemberRepository
{
    List<MemberOverview> Search(string? keyword, string? status);
    MemberOverview? GetOverview(int memberId);
    Member? GetById(int memberId);
    int Insert(Member member);
    void Update(Member member);
    void UpdateStatus(int memberId, string status);
    bool PhoneExists(string phone, int? excludeMemberId);
}

public interface IPackageRepository
{
    List<PackagePerformance> GetAll(string? keyword, bool? isActive);
    List<MembershipPackage> GetActive();
    MembershipPackage? GetById(int packageId);
    int Insert(MembershipPackage package);
    void Update(MembershipPackage package);
    bool CodeExists(string code, int? excludePackageId);
    void SetActive(int packageId, bool isActive);
}

public interface IMembershipRepository
{
    MembershipDetail? Register(int memberId, int packageId, DateTime startDate, decimal? amountPaid, string? paymentMethod, string? notes, int? createdBy);
    MembershipDetail? Upgrade(int membershipId, int newPackageId, decimal? amountPaid, string? paymentMethod, string? notes, int? createdBy);
    void Cancel(int membershipId);
    MembershipDetail? GetById(int membershipId);
    List<MembershipDetail> GetByMember(int memberId);
    MembershipDetail? GetLatestForMember(int memberId);
    List<MemberOverview> GetExpiringSoon(int days);
}

public interface ICheckInRepository
{
    AttendanceDetail CheckIn(int memberId, string? note, int? createdBy);
    AttendanceDetail CheckOut(int checkInId);
    AttendanceDetail? GetById(int checkInId);
    List<AttendanceDetail> GetToday();
    List<AttendanceDetail> GetOpen();
    List<AttendanceDetail> GetRecent(int top);
    List<AttendanceDetail> GetByMember(int memberId, int top);
}

public interface ITrainerRepository
{
    List<TrainerWorkload> Search(string? keyword, string? status);
    List<Trainer> GetActive();
    Trainer? GetById(int trainerId);
    int Insert(Trainer trainer);
    void Update(Trainer trainer);
    void UpdateStatus(int trainerId, string status);
    bool PhoneExists(string phone, int? excludeTrainerId);
}

public interface IPtRepository
{
    List<PtContractDetail> GetContracts(string? keyword, string? status);
    List<PtContractDetail> GetActiveContracts();
    PtContractDetail? GetContract(int contractId);
    int CreateContract(int memberId, int trainerId, DateTime startDate, DateTime endDate, int totalSessions, decimal price, string? paymentMethod, string? notes, int? createdBy);
    void CompleteSession(int contractId, DateTime sessionDate, int durationMinutes, string? notes, int? createdBy);
    void CancelContract(int contractId);
    List<PtSessionDetail> GetSessions(int? contractId, int top);
}

public interface IDashboardRepository
{
    DashboardStats GetStats();
    List<MonthlyRevenue> GetMonthlyRevenue(int months);
    List<MemberOverview> GetExpiringSoon(int days);
    List<AttendanceDetail> GetRecentCheckIns(int top);
}

public interface IReportRepository
{
    ReportSummary GetSummary(DateTime fromDate, DateTime toDate);
    List<MonthlyRevenue> GetMonthlyRevenue(DateTime fromDate, DateTime toDate);
    List<RevenueByPackage> GetRevenueByPackage(DateTime fromDate, DateTime toDate);
    List<TopTrainer> GetTopTrainers(DateTime fromDate, DateTime toDate, int top);
    List<HourlyAttendance> GetAttendanceByHour(DateTime fromDate, DateTime toDate);
    List<RenewalRatePoint> GetRenewalRates(DateTime fromDate, DateTime toDate);
    List<StatusCount> GetMemberStatusBreakdown();
    List<PackagePerformance> GetPackagePerformance();
    List<PaymentDetail> GetPayments(DateTime fromDate, DateTime toDate);
}

public interface IPaymentRepository
{
    List<PaymentDetail> GetByMember(int memberId);
    List<PaymentDetail> GetRecent(int top);
    PaymentDetail? GetById(int paymentId);
    void Refund(int paymentId, string? reason, int? refundedBy);
}

public interface IScheduleRepository
{
    List<PtScheduleDetail> Search(string? keyword, string? status);
    PtScheduleDetail? GetById(int scheduleId);
    int CreateSchedule(int contractId, DateTime scheduleDate, TimeSpan startTime, int durationMinutes, string? room, string? notes, int? createdBy);
    bool HasRoomConflict(DateTime scheduleDate, TimeSpan startTime, int durationMinutes, string room);
    void CompleteSchedule(int scheduleId, string? notes, int? createdBy);
    void CancelSchedule(int scheduleId);
}

public interface IAlertRepository
{
    void LogEmail(EmailLog log);
    List<EmailLog> GetRecent(int top);
    List<EmailLog> GetLatestPerMembership();
}

public interface IEmailSender
{
    EmailSendResult Send(string toEmail, string toName, string subject, string htmlBody);
}

/// <summary>Thông số kết nối do người dùng cấu hình ở màn hình đăng nhập.</summary>
public sealed class ConnectionOptions
{
    public string Server { get; set; } = @".\SQLEXPRESS";
    public string Database { get; set; } = "GymProDB";
    public bool IntegratedSecurity { get; set; } = true;
    public string? Username { get; set; }
    public string? Password { get; set; }
}

public interface IDatabaseTester
{
    string BuildConnectionString(ConnectionOptions options);
    void TestConnection(ConnectionOptions options);
}
