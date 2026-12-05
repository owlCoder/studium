namespace Application.Groups;

/* ---------- Priča NT: očuvanje pristupa ranijim predajama ----------
 * Pristup studenta sopstvenim predajama (radovima) zavisi ISKLJUČIVO od toga ko je vlasnik rada.
 * Ne zavisi od trenutnog članstva u grupi niti od ciljne publike sadržaja/zadatka. Zato promena
 * grupe (priča ID), završetak članstva ili izmena ciljne publike (priča AO) ne oduzimaju studentu
 * uvid u ono što je ranije predao.
 *
 * Napomena: kod za predaje i radove (ST-006/ST-012) nije u ovoj grani; ova politika je jedino
 * mesto koje te module obavezuje na pravilo, a scenariji su pokriveni testovima. Povezivanje je
 * posao vlasnika tih modula (vidi ADR, otvorena pitanja).
 * ---------------------------------------------------------------- */
public static class OwnWorkAccessPolicy
{
    public static bool CanAccess(Guid requestingStudentId, Guid workOwnerStudentId)
    {
        return requestingStudentId != Guid.Empty && requestingStudentId == workOwnerStudentId;
    }
}
