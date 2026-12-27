using GymPro.Domain.Models;
using Microsoft.Data.SqlClient;

namespace GymPro.Data;

/// <summary>Ánh xạ SqlDataReader sang mô hình miền (thủ công, tường minh).</summary>
internal static class Mappers
{
    public static MemberOverview MapMemberOverview(SqlDataReader r) => new()
    {
        MemberId = r.Int("MemberId"),
        MemberCode = r.Str("MemberCode"),
        CardCode = r.Str("CardCode"),
        FullName = r.Str("FullName"),
        Gender = r.Str("Gender"),
        DateOfBirth = r.Date("DateOfBirth"),
        Age = r.Int("Age"),
        Phone = r.Str("Phone"),
        Email = r.StrN("Email"),
        Address = r.StrN("Address"),
        JoinDate = r.Date("JoinDate"),
        MemberStatus = r.Str("MemberStatus"),
        EmergencyContact = r.StrN("EmergencyContact"),
        Notes = r.StrN("Notes"),
        CreatedAt = r.Date("CreatedAt"),
        MembershipId = r.IntN("MembershipId"),
        PackageId = r.IntN("PackageId"),
        PackageName = r.StrN("PackageName"),
        MembershipStartDate = r.DateN("MembershipStartDate"),
        MembershipEndDate = r.DateN("MembershipEndDate"),
        MembershipStatus = r.StrN("MembershipStatus"),
        DaysRemaining = r.IntN("DaysRemaining"),
        TotalDays = r.IntN("TotalDays"),
        LastAmountPaid = r.DecN("LastAmountPaid"),
        TotalCheckIns = r.Int("TotalCheckIns"),
        CheckInsToday = r.Int("CheckInsToday"),
        ActivePtContracts = r.Int("ActivePtContracts")
    };

    public static MembershipDetail MapMembershipDetail(SqlDataReader r) => new()
    {
        MembershipId = r.Int("MembershipId"),
        MemberId = r.Int("MemberId"),
        MemberCode = r.Str("MemberCode"),
        CardCode = r.Str("CardCode"),
        MemberName = r.Str("MemberName"),
        MemberPhone = r.Str("MemberPhone"),
        PackageId = r.Int("PackageId"),
        PackageCode = r.Str("PackageCode"),
        PackageName = r.Str("PackageName"),
        DurationDays = r.Int("DurationDays"),
        PackageListPrice = r.Dec("PackageListPrice"),
        StartDate = r.Date("StartDate"),
        EndDate = r.Date("EndDate"),
        AmountPaid = r.Dec("AmountPaid"),
        StoredStatus = r.Str("StoredStatus"),
        Notes = r.StrN("Notes"),
        CreatedAt = r.Date("CreatedAt"),
        EffectiveStatus = r.Str("EffectiveStatus"),
        DaysRemaining = r.Int("DaysRemaining"),
        TotalDays = r.Int("TotalDays")
    };

    public static PackagePerformance MapPackagePerformance(SqlDataReader r) => new()
    {
        PackageId = r.Int("PackageId"),
        PackageCode = r.Str("PackageCode"),
        PackageName = r.Str("PackageName"),
        DurationDays = r.Int("DurationDays"),
        Price = r.Dec("Price"),
        Description = r.StrN("Description"),
        IsActive = r.Bit("IsActive"),
        TotalSold = r.Int("TotalSold"),
        ValidSold = r.Int("ValidSold"),
        ActiveSubscribers = r.Int("ActiveSubscribers"),
        TotalRevenue = r.Dec("TotalRevenue")
    };

    public static AttendanceDetail MapAttendance(SqlDataReader r) => new()
    {
        CheckInId = r.Int("CheckInId"),
        MemberId = r.Int("MemberId"),
        MemberCode = r.Str("MemberCode"),
        MemberName = r.Str("MemberName"),
        MemberPhone = r.Str("MemberPhone"),
        MembershipId = r.Int("MembershipId"),
        PackageName = r.Str("PackageName"),
        CheckInTime = r.Date("CheckInTime"),
        CheckOutTime = r.DateN("CheckOutTime"),
        AttendanceDate = r.Date("AttendanceDate"),
        CheckInTimeText = r.Str("CheckInTimeText"),
        CheckOutTimeText = r.StrN("CheckOutTimeText"),
        DurationMinutes = r.IntN("DurationMinutes"),
        AttendanceStatus = r.Str("AttendanceStatus"),
        Note = r.StrN("Note")
    };

    public static TrainerWorkload MapTrainerWorkload(SqlDataReader r) => new()
    {
        TrainerId = r.Int("TrainerId"),
        TrainerCode = r.Str("TrainerCode"),
        FullName = r.Str("FullName"),
        Gender = r.Str("Gender"),
        Phone = r.Str("Phone"),
        Email = r.StrN("Email"),
        Specialization = r.Str("Specialization"),
        HireDate = r.Date("HireDate"),
        Bio = r.StrN("Bio"),
        Status = r.Str("Status"),
        ActiveContracts = r.Int("ActiveContracts"),
        TotalContracts = r.Int("TotalContracts"),
        TotalSessionsDone = r.Int("TotalSessionsDone"),
        SessionsThisMonth = r.Int("SessionsThisMonth"),
        MinutesThisMonth = r.Int("MinutesThisMonth")
    };

    public static PtContractDetail MapPtContract(SqlDataReader r) => new()
    {
        ContractId = r.Int("ContractId"),
        ContractCode = r.Str("ContractCode"),
        MemberId = r.Int("MemberId"),
        MemberCode = r.Str("MemberCode"),
        MemberName = r.Str("MemberName"),
        MemberPhone = r.Str("MemberPhone"),
        TrainerId = r.Int("TrainerId"),
        TrainerCode = r.Str("TrainerCode"),
        TrainerName = r.Str("TrainerName"),
        Specialization = r.Str("Specialization"),
        StartDate = r.Date("StartDate"),
        EndDate = r.Date("EndDate"),
        TotalSessions = r.Int("TotalSessions"),
        UsedSessions = r.Int("UsedSessions"),
        RemainingSessions = r.Int("RemainingSessions"),
        ScheduledSessions = r.Int("ScheduledSessions"),
        AvailableSessions = r.Int("AvailableSessions"),
        Price = r.Dec("Price"),
        StoredStatus = r.Str("StoredStatus"),
        Notes = r.StrN("Notes"),
        CreatedAt = r.Date("CreatedAt"),
        EffectiveStatus = r.Str("EffectiveStatus"),
        DaysRemaining = r.Int("DaysRemaining"),
        ProgressPercent = r.Dbl("ProgressPercent")
    };

    public static MonthlyRevenue MapMonthlyRevenue(SqlDataReader r) => new()
    {
        RevenueMonth = r.Date("RevenueMonth"),
        RevenueYear = r.Int("RevenueYear"),
        RevenueMonthNo = r.Int("RevenueMonthNo"),
        TotalRevenue = r.Dec("TotalRevenue"),
        MembershipRevenue = r.Dec("MembershipRevenue"),
        PtRevenue = r.Dec("PtRevenue"),
        TransactionCount = r.Int("TransactionCount")
    };

    public static PaymentDetail MapPayment(SqlDataReader r) => new()
    {
        PaymentId = r.Int("PaymentId"),
        PaymentCode = r.Str("PaymentCode"),
        MemberId = r.Int("MemberId"),
        MemberCode = r.Str("MemberCode"),
        MemberName = r.Str("MemberName"),
        PaymentType = r.Str("PaymentType"),
        ReferenceId = r.IntN("ReferenceId"),
        Description = r.Str("Description"),
        Amount = r.Dec("Amount"),
        PaymentMethod = r.Str("PaymentMethod"),
        PaidAt = r.Date("PaidAt"),
        Notes = r.StrN("Notes"),
        CreatedByName = r.Str("CreatedByName"),
        Status = r.Str("Status"),
        RefundedAt = r.DateN("RefundedAt"),
        RefundAmount = r.DecN("RefundAmount"),
        RefundReason = r.StrN("RefundReason"),
        RefundedByName = r.Str("RefundedByName")
    };

    public static PtScheduleDetail MapSchedule(SqlDataReader r) => new()
    {
        ScheduleId = r.Int("ScheduleId"),
        ScheduleCode = r.Str("ScheduleCode"),
        ContractId = r.Int("ContractId"),
        ContractCode = r.Str("ContractCode"),
        MemberId = r.Int("MemberId"),
        MemberCode = r.Str("MemberCode"),
        MemberName = r.Str("MemberName"),
        MemberPhone = r.Str("MemberPhone"),
        TrainerId = r.Int("TrainerId"),
        TrainerCode = r.Str("TrainerCode"),
        TrainerName = r.Str("TrainerName"),
        Specialization = r.Str("Specialization"),
        ScheduleDate = r.Date("ScheduleDate"),
        StartTime = r.Time("StartTime"),
        EndTime = r.Time("EndTime"),
        StartTimeText = r.Str("StartTimeText"),
        EndTimeText = r.Str("EndTimeText"),
        DurationMinutes = r.Int("DurationMinutes"),
        StartDateTime = r.Date("StartDateTime"),
        IsPast = r.Bit("IsPast"),
        Room = r.StrN("Room"),
        Status = r.Str("Status"),
        Notes = r.StrN("Notes"),
        CreatedAt = r.Date("CreatedAt")
    };

    public static EmailLog MapEmailLog(SqlDataReader r) => new()
    {
        LogId = r.Int("LogId"),
        MemberId = r.Int("MemberId"),
        MembershipId = r.IntN("MembershipId"),
        MemberName = r.Str("MemberName"),
        EmailTo = r.Str("EmailTo"),
        Subject = r.Str("Subject"),
        Status = r.Str("Status"),
        ErrorMessage = r.StrN("ErrorMessage"),
        SentAt = r.Date("SentAt")
    };

    public static RenewalRatePoint MapRenewalRate(SqlDataReader r) => new()
    {
        RenewalMonth = r.Date("RenewalMonth"),
        RenewalYear = r.Int("RenewalYear"),
        RenewalMonthNo = r.Int("RenewalMonthNo"),
        DueMembers = r.Int("DueMembers"),
        RenewedMembers = r.Int("RenewedMembers"),
        LostMembers = r.Int("LostMembers"),
        RenewalRate = r.Dec("RenewalRate")
    };
}
