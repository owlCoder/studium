using System;
using Application.Contracts;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public class UpdateTeamTaskRequestTests
{
    [Test]
    public void Konstruktor_PostavljaSvaPolja()
    {
        Guid taskId = Guid.NewGuid();
        Guid fazaId = Guid.NewGuid();
        Guid odgovorna = Guid.NewGuid();
        Guid autor = Guid.NewGuid();

        UpdateTeamTaskRequest zahtev = new(taskId, "Naziv", "Opis", fazaId, odgovorna, autor);

        Assert.That(zahtev.TaskId, Is.EqualTo(taskId));
        Assert.That(zahtev.Name, Is.EqualTo("Naziv"));
        Assert.That(zahtev.Description, Is.EqualTo("Opis"));
        Assert.That(zahtev.PhaseId, Is.EqualTo(fazaId));
        Assert.That(zahtev.ResponsibleMemberId, Is.EqualTo(odgovorna));
        Assert.That(zahtev.UpdatedBy, Is.EqualTo(autor));
    }

    [Test]
    public void PrazanKonstruktor_PostavljaPodrazumevaneVrednosti()
    {
        UpdateTeamTaskRequest zahtev = new();

        Assert.That(zahtev.TaskId, Is.EqualTo(Guid.Empty));
        Assert.That(zahtev.Name, Is.EqualTo(string.Empty));
        Assert.That(zahtev.Description, Is.EqualTo(string.Empty));
        Assert.That(zahtev.PhaseId, Is.EqualTo(Guid.Empty));
        Assert.That(zahtev.ResponsibleMemberId, Is.EqualTo(Guid.Empty));
        Assert.That(zahtev.UpdatedBy, Is.EqualTo(Guid.Empty));
    }
}
