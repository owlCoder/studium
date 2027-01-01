using Application.Access;

namespace Application.Academic;

/// <summary>
/// ST-004: zahtev za istoriju izvođenja jednog predmeta (ko traži i za koji predmet).
/// </summary>
public sealed record ListCourseOfferingsQuery(UserContext RequestedBy, Guid CourseId);
