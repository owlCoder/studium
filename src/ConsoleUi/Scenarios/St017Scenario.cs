using System.Globalization;
using Application.Notifications;
using Domain.Notifications;
using Infrastructure.Notifications;

namespace ConsoleUi.Scenarios;

/// <summary>
/// Demonstracija ST-017 (sistemska obaveštenja) nad sintetičkim podacima u memoriji:
/// nastanak obaveštenja, lista sa brojem nepročitanih i označavanje pročitanog.
/// Pokretanje: <c>dotnet run --project src/ConsoleUi -- st-017</c>.
/// </summary>
public static class St017Scenario
{
    private static readonly TimeZoneInfo LocalZone =
        TimeZoneInfo.TryFindSystemTimeZoneById("Europe/Belgrade", out var zone) ? zone
        : TimeZoneInfo.TryFindSystemTimeZoneById("Central European Standard Time", out var windowsZone) ? windowsZone
        : TimeZoneInfo.Utc;

    public static async Task RunAsync()
    {
        Console.WriteLine("STUDIUM | ST-017: sistemska obaveštenja (sintetički podaci u memoriji)");
        Console.WriteLine();

        var store = new InMemoryNotificationRepository();
        var recorder = new RecordNotificationHandler(store, TimeProvider.System);
        var list = new ListMyNotificationsHandler(store);
        var markRead = new MarkNotificationReadHandler(store, store);

        var ana = Guid.NewGuid();
        var marko = Guid.NewGuid();

        Console.WriteLine("1) Nastavnik objavljuje materijal; Ana i Marko dobijaju obaveštenje.");
        var published = new RecordNotificationCommand(
            new[] { ana, marko },
            NotificationEventType.ContentPublished,
            new SourceReference(SourceType.Material, Guid.NewGuid()),
            "Objavljen je novi materijal: Predavanje 5",
            "content-published:predavanje-5");
        Console.WriteLine($"   Napravljeno obaveštenja: {await recorder.HandleAsync(published)}");

        Console.WriteLine("2) Isti događaj obrađen još jednom: nema duplikata.");
        Console.WriteLine($"   Napravljeno obaveštenja: {await recorder.HandleAsync(published)}");

        Console.WriteLine("3) Objavljen pregled Aninog rada; obaveštenje dobija samo Ana.");
        await recorder.HandleAsync(new RecordNotificationCommand(
            new[] { ana },
            NotificationEventType.ReviewPublished,
            new SourceReference(SourceType.Submission, Guid.NewGuid()),
            "Dostupan je pregled rada: Domaći zadatak 2",
            "review-published:domaci-2"));
        Console.WriteLine();

        await PrintAsync("Anina obaveštenja", list, ana);
        await PrintAsync("Markova obaveštenja", list, marko);

        Console.WriteLine("4) Ana označava najnovije obaveštenje kao pročitano.");
        // Lista može biti prazna, pa se prvi element ne uzima bez provere.
        var anasItems = (await list.HandleAsync(ana)).Items;
        if (anasItems.Count == 0)
        {
            Console.WriteLine("   Ana nema obaveštenja, pa nema šta da označi.");
            return;
        }

        var newest = anasItems[0];
        Console.WriteLine($"   Rezultat: {await markRead.HandleAsync(newest.Id, ana)}");
        Console.WriteLine("5) Marko pokušava da označi Anino obaveštenje: ponaša se kao da ne postoji.");
        Console.WriteLine($"   Rezultat: {await markRead.HandleAsync(newest.Id, marko)}");
        Console.WriteLine();

        await PrintAsync("Anina obaveštenja posle čitanja", list, ana);
    }

    private static async Task PrintAsync(string title, ListMyNotificationsHandler list, Guid userId)
    {
        var result = await list.HandleAsync(userId);
        Console.WriteLine($"{title} (nepročitanih: {result.UnreadCount}):");
        foreach (var item in result.Items)
        {
            var time = TimeZoneInfo.ConvertTime(item.CreatedAt, LocalZone)
                .ToString("dd.MM.yyyy. HH:mm", CultureInfo.InvariantCulture);
            var mark = item.IsRead ? "  " : "* ";
            Console.WriteLine($"   {mark}{time}  {item.Summary}");
        }
        Console.WriteLine();
    }
}
