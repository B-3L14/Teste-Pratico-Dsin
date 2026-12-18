namespace Teste_Pratico.DTOs.Dashboard;

public record WeeklyDashboardResponse(
    DateTime WeekStart,
    DateTime WeekEnd,
    int TotalAppointments,
    int PendingAppointments,
    int ConfirmedAppointments,
    int CompletedAppointments,
    int CancelledAppointments,
    decimal CompletionRate,
    decimal RealizedRevenue,
    decimal ExpectedRevenue,
    IReadOnlyCollection<TopTreatmentResponse> TopTreatments);
