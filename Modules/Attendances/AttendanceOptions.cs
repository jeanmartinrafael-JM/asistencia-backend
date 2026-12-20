namespace BackEnd.Modules.Attendances;

// Regla de puntualidad leída de appsettings (sección "Attendance")
public class AttendanceOptions {
  public string WorkStartTime { get; set; } = "08:00";
  public int GraceMinutes { get; set; }
}
