namespace Application.Reviews;

/// <summary>Ishod čuvanja ili objave pregleda; endpoint ga preslikava u HTTP status.</summary>
public enum ReviewCommandResult
{
    Success,
    /// <summary>Neispravan unos (prazan komentar, nedostaje ili je pogrešan rok i sl.).</summary>
    Invalid,
    /// <summary>Predaja ili nacrt pregleda ne postoje.</summary>
    NotFound,
    /// <summary>Korisnik nije angažovan na izvođenju ili nije autor nacrta.</summary>
    Forbidden,
    /// <summary>Pregled je već objavljen i ne može se menjati.</summary>
    AlreadyPublished
}
