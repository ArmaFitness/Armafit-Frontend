using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace ArmaFit.Web;

// Mirrors ArmaFit-API/Models/Dtos.cs.
public enum UserRole { Trainer, Athlete, Admin }
public enum BiologicalSex { Male, Female, Other }
public enum ActivityLevel { Sedentary, LightlyActive, ModeratelyActive, VeryActive, ExtremelyActive }
public enum InvitationStatus { Pending, Active, Declined, Ended }

public record User(int Id, string Email, string FullName, UserRole Role, bool IsActive, DateTime CreatedAt);
public record Session(string AccessToken, string RefreshToken, User User);
public record Paged<T>(List<T> Items, int Page, int TotalPages, int TotalCount);
public record Invitation(int Id, int TrainerId, string TrainerName, int AthleteId, string AthleteName, InvitationStatus Status, DateTime InvitedAt);
public record Exercise(int Id, string Name, string? Description);
public record Plan(int Id, string Name, string? Description, int CreatedBy, int AthleteId, DateTime UpdatedAt);
public record Workout(int Id, int WorkoutPlanId, string Name, int DayNumber);
public record WorkoutExercise(int Id, int ExerciseId, string ExerciseName, int Sets, int? Reps, decimal? WeightKg, int? OrderIndex);
public record LogSet(int ExerciseId, int SetNumber, decimal WeightKg, int Reps);
public record WorkoutLog(int Id, int UserId, DateTime LoggedAt, string? Notes, List<LogSet> Sets);
public record ProgressPoint(DateTime Date, decimal MaxWeightKg, decimal VolumeKg);
public record ExerciseProgress(int ExerciseId, string ExerciseName, List<ProgressPoint> Points);

// ---------- Forms (request bodies, validated like the API does) ----------

public class LoginForm
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required] public string Password { get; set; } = "";
}

public class RegisterForm
{
    [Required, EmailAddress, MaxLength(255)] public string Email { get; set; } = "";
    [Required, MinLength(6)] public string Password { get; set; } = "";
    [Display(Name = "Full name"), Required, MaxLength(100)] public string FullName { get; set; } = "";
    public UserRole Role { get; set; } = UserRole.Athlete;
    public DateOnly? DateOfBirth { get; set; }
    public BiologicalSex? Sex { get; set; }
    [Display(Name = "Height"), Range(50, 250)] public decimal? HeightCm { get; set; }
    public ActivityLevel ActivityLevel { get; set; } = ActivityLevel.ModeratelyActive;
}

public class PlanForm
{
    [Required, MaxLength(100)] public string Name { get; set; } = "";
    [MaxLength(1000)] public string? Description { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Choose an athlete.")] public int AthleteId { get; set; }
}

public class WorkoutForm
{
    [Required, MaxLength(100)] public string Name { get; set; } = "";
    [Range(1, 7)] public int DayNumber { get; set; } = 1;
}

public class WorkoutExerciseForm
{
    [Range(1, int.MaxValue, ErrorMessage = "Choose an exercise.")] public int ExerciseId { get; set; }
    [Range(1, 20)] public int Sets { get; set; } = 3;
    [Range(1, 100)] public int? Reps { get; set; }
    [Range(0, 1000)] public decimal? WeightKg { get; set; }
    [Range(0, 100)] public int? OrderIndex { get; set; }
}

public class ExerciseForm
{
    [Required, MaxLength(100)] public string Name { get; set; } = "";
    [MaxLength(1000)] public string? Description { get; set; }
}

public class InviteForm
{
    [Display(Name = "Trainer email"), Required, EmailAddress] public string TrainerEmail { get; set; } = "";
}

public class LogForm
{
    public int WorkoutId { get; set; }
    [MaxLength(1000)] public string? Notes { get; set; }
    public List<LogSetRow> Sets { get; set; } = [];
}

// Validated by the native min/max/required attributes of its inputs.
public class LogSetRow
{
    public int ExerciseId { get; set; }
    public int SetNumber { get; set; }
    public decimal WeightKg { get; set; }
    public int Reps { get; set; }
    [JsonIgnore] public string ExerciseName { get; set; } = "";
}

public static class Labels
{
    /// <summary>LightlyActive -> "Lightly active".</summary>
    public static string Label(this Enum value) =>
        Regex.Replace(value.ToString(), "(?<!^)[A-Z]", m => " " + m.Value.ToLowerInvariant());

    /// <summary>API day number: 1 = Monday ... 7 = Sunday.</summary>
    public static string DayName(int day) => ((DayOfWeek)(day % 7)).ToString();
}
