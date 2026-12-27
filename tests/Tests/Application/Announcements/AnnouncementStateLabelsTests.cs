using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Application.Announcements;
using Domain.Announcements;
using NUnit.Framework;

namespace Tests.Application.Announcements;

[TestFixture]
public sealed class AnnouncementStateLabelsTests
{
    [TestCase(AnnouncementState.Draft, "Nacrt")]
    [TestCase(AnnouncementState.Published, "Objavljeno")]
    [TestCase(AnnouncementState.Withdrawn, "Povučeno")]
    [TestCase((AnnouncementState)0, "")]
    public void For_WhenState_ReturnsLabel(AnnouncementState state, string label)
    {
        Assert.That(AnnouncementStateLabels.For(state), Is.EqualTo(label));
    }


    [TestCase("")]
    [TestCase("sve")]
    [TestCase("3")]
    public void TryParse_WhenTextIsNotAState_ReturnsFalse(string text)
    {
        Assert.That(AnnouncementStateLabels.TryParse(text, out _), Is.False);

    }

}
