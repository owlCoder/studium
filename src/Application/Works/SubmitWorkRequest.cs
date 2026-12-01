namespace Application.Works;

/// <summary>
/// Ulazni model za predaju rada (T2).
/// </summary>
public sealed record SubmitWorkRequest(Guid StudentId, string Title);
