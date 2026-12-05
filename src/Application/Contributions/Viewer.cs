namespace Application.Contributions;

public enum ViewerRole { Student, Teacher }

// Koristi ga ContributionReviewHandler (potvrda / vraćanje na dopunu).
// Pregled doprinosa (Read) koristi ContributionViewer.
public record Viewer(Guid UserId, ViewerRole Role);
