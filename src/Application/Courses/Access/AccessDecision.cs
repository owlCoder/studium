namespace Application.Courses.Access;

public enum AccessDecision
{
    Unauthenticated, // podrazumevano: nema identiteta, nalog ne postoji, deaktiviran ili neaktiviran
    Forbidden,       // nalog je u redu, ali uloga nije dozvoljena
    Allowed
}
